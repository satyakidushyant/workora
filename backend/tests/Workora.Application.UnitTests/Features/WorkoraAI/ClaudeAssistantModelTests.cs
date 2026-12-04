using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Domain.Enums;
using Workora.Infrastructure.Ai;
using Xunit;

namespace Workora.Application.UnitTests.Features.WorkoraAI;

/// <summary>Runs the Claude model against a fake Messages API: no call leaves the machine.</summary>
public class ClaudeAssistantModelTests
{
    private sealed class FakeApi : HttpMessageHandler
    {
        private readonly Queue<string> _replies;

        public FakeApi(params string[] replies) => _replies = new Queue<string>(replies);

        public List<JsonDocument> Requests { get; } = [];

        public List<HttpRequestMessage> Messages { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Messages.Add(request);
            Requests.Add(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(_replies.Dequeue(), Encoding.UTF8, "application/json") };
        }
    }

    private static string Message(string stopReason, params object[] content) => JsonSerializer.Serialize(new
    {
        id = "msg_1", type = "message", role = "assistant", model = "claude-opus-5-5", content,
        stop_reason = stopReason, stop_sequence = (string?)null, usage = new { input_tokens = 10, output_tokens = 5 }
    });

    private static readonly ClaudeSettings Settings = new() { ApiKey = "test-key", BaseUrl = "http://fake.local" };

    private static (ClaudeAssistantModel Model, FakeApi Api) Make(params string[] replies)
    {
        var api = new FakeApi(replies);
        return (new ClaudeAssistantModel(Settings, new HttpClient(api)), api);
    }

    private static AssistantModelRequest Ask(string question, List<(AssistantTopic, string?)> calls, params AssistantTopic[] topics) =>
        new(question, [new AssistantTurnDto(false, "Hello! Ask me anything."), new AssistantTurnDto(true, "Hi")],
            topics.Select(AssistantToolInfo.Of).ToList(), new DateOnly(2026, 12, 4),
            (topic, search, _) =>
            {
                calls.Add((topic, search));
                return Task.FromResult(new AssistantToolResult(topic, true, "Found 1 policy.", [new AssistantFactDto("Travel", "Book through HR")]));
            });

    [Fact]
    public void Claude_is_off_without_an_api_key()
    {
        new ClaudeAssistantModel(new ClaudeSettings()).IsEnabled.Should().BeFalse();
        new ClaudeAssistantModel(Settings).IsEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task A_tool_call_runs_the_lookup_as_the_caller_and_its_result_goes_back_to_claude()
    {
        var (model, api) = Make(
            Message("tool_use",
                new { type = "thinking", thinking = "", signature = "sig-1" },
                new { type = "tool_use", id = "toolu_1", name = "find_company_policies", input = new { search = "travel" } }),
            Message("end_turn", new { type = "text", text = "Book travel through HR." }));
        var calls = new List<(AssistantTopic, string?)>();

        var reply = await model.AskAsync(Ask("What is the travel policy?", calls, AssistantTopic.Policies, AssistantTopic.LeaveBalance), CancellationToken.None);

        reply!.Text.Should().Be("Book travel through HR.");
        reply.Lookups.Should().ContainSingle(l => l.Topic == AssistantTopic.Policies);
        calls.Should().Equal((AssistantTopic.Policies, "travel"));

        var sent = api.Messages[0];
        sent.Headers.Authorization!.ToString().Should().Be("Bearer test-key", "the SDK sends the configured key, never a credential found on the machine");
        var first = api.Requests[0].RootElement;
        first.GetProperty("model").GetString().Should().Be("claude-opus-5-5");
        first.GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString())
            .Should().Equal("find_company_policies", "get_my_leave_balances");
        var messages = first.GetProperty("messages").EnumerateArray().ToList();
        messages.Should().HaveCount(1, "a leading assistant greeting is dropped and the two user messages are joined");
        messages[0].GetProperty("content").GetString().Should().Be("Hi\n\nWhat is the travel policy?");

        var second = api.Requests[1].RootElement.GetProperty("messages").EnumerateArray().ToList();
        second.Should().HaveCount(3);
        var echoed = second[1].GetProperty("content").EnumerateArray().ToList();
        echoed[0].GetProperty("signature").GetString().Should().Be("sig-1", "thinking goes back unchanged");
        var result = second[2].GetProperty("content")[0];
        result.GetProperty("tool_use_id").GetString().Should().Be("toolu_1");
        result.GetProperty("content").ToString().Should().Contain("Book through HR");
    }

    [Fact]
    public async Task A_tool_that_was_not_offered_is_not_run()
    {
        var (model, api) = Make(
            Message("tool_use", new { type = "tool_use", id = "toolu_1", name = "get_my_latest_payslip", input = new { } }),
            Message("end_turn", new { type = "text", text = "You do not have access to that." }));
        var calls = new List<(AssistantTopic, string?)>();

        var reply = await model.AskAsync(Ask("What is my salary?", calls, AssistantTopic.Policies), CancellationToken.None);

        calls.Should().BeEmpty();
        reply!.Lookups.Should().BeEmpty();
        api.Requests[1].RootElement.GetProperty("messages")[2].GetProperty("content")[0].GetProperty("content").ToString()
            .Should().Contain("do not have access");
    }

    [Fact]
    public async Task A_refusal_or_an_empty_answer_gives_no_reply()
    {
        var (refused, _) = Make(Message("refusal", new { type = "text", text = "" }));
        (await refused.AskAsync(Ask("x", [], AssistantTopic.Policies), CancellationToken.None)).Should().BeNull();

        var (empty, _) = Make(Message("end_turn"));
        (await empty.AskAsync(Ask("x", [], AssistantTopic.Policies), CancellationToken.None)).Should().BeNull();
    }
}
