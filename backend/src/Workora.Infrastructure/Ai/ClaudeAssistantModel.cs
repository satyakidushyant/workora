using System.Globalization;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Beta;
using Anthropic.Models.Beta.Messages;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Infrastructure.Ai;

/// <summary>
/// Answers assistant questions with Claude (Messages API with tool use). Claude sees the question, the earlier messages and what the
/// caller's own lookups return, nothing else: every lookup runs as the caller through Workora's handlers, so only the caller's
/// tenant data is sent (FR-36.6). A refusal, an empty answer or too many tool rounds return null, and built-in matching answers.
/// </summary>
public sealed class ClaudeAssistantModel : IAssistantModel
{
    private const string SearchProperty = "search";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ClaudeSettings _settings;
    private readonly Lazy<IAnthropicClient> _client;

    /// <summary>Initializes a new instance of the <see cref="ClaudeAssistantModel"/> class.</summary>
    /// <param name="settings">The connection settings.</param>
    /// <param name="httpClient">The HTTP client to use; null for the SDK's own.</param>
    public ClaudeAssistantModel(ClaudeSettings settings, HttpClient? httpClient = null)
    {
        _settings = settings;
        _client = new Lazy<IAnthropicClient>(() =>
        {
            IAnthropicClient client = new AnthropicClient
            {
                ApiKey = settings.ApiKey,
                Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds),
                MaxRetries = 1
            };
            if (!string.IsNullOrWhiteSpace(settings.BaseUrl)) client = client.WithOptions(o => o with { BaseUrl = settings.BaseUrl });
            if (httpClient != null) client = client.WithOptions(o => o with { HttpClient = httpClient });
            return client;
        });
    }

    /// <inheritdoc />
    public bool IsEnabled => _settings.IsEnabled;

    /// <inheritdoc />
    public async Task<AssistantModelReply?> AskAsync(AssistantModelRequest request, CancellationToken cancellationToken)
    {
        var messages = Conversation(request);
        var tools = request.Tools.Select(ToolOf).ToList();
        var lookups = new List<AssistantToolResult>();

        for (var round = 0; round <= AssistantLimits.MaxToolRounds; round++)
        {
            var response = await _client.Value.Beta.Messages.Create(new MessageCreateParams
            {
                Model = _settings.Model,
                MaxTokens = _settings.MaxTokens,
                System = string.Format(CultureInfo.InvariantCulture, AiMessages.ClaudeSystemPromptFormat, request.Today.ToDateTime(TimeOnly.MinValue)),
                Messages = messages,
                Tools = tools,
                OutputConfig = new BetaOutputConfig { Effort = EffortOf(_settings.Effort) },
                // A request a safety classifier declines is answered by a fallback model in the same call.
                Betas = [AnthropicBeta.ServerSideFallback2026_07_01],
                Fallbacks = new Default()
            }, cancellationToken);

            if (response.StopReason == BetaStopReason.Refusal) return null;

            var text = string.Join("\n\n", response.Content.Select(b => b.TryPickText(out var t) ? t.Text : null).Where(t => !string.IsNullOrWhiteSpace(t)));
            var toolUses = response.Content.Select(b => b.TryPickToolUse(out var u) ? u : null).OfType<BetaToolUseBlock>().ToList();
            if (response.StopReason != BetaStopReason.ToolUse || toolUses.Count == 0)
            {
                return string.IsNullOrWhiteSpace(text) ? null : new AssistantModelReply(text, lookups);
            }

            if (round == AssistantLimits.MaxToolRounds) return null;

            var results = new List<BetaContentBlockParam>();
            foreach (var use in toolUses)
            {
                var result = await RunAsync(use, request, cancellationToken);
                if (result != null) lookups.Add(result);
                results.Add(new BetaToolResultBlockParam
                {
                    ToolUseID = use.ID,
                    Content = result == null
                        ? AiMessages.TopicNotAllowed
                        : JsonSerializer.Serialize(new { found = result.Found, answer = result.Reply, facts = result.Facts }, Json)
                });
            }

            messages.Add(new BetaAssistantMessageParam { Content = Echo(response) });
            messages.Add(new BetaUserMessageParam { Content = results });
        }

        return null;
    }

    /// <summary>Runs the lookup a tool call names, as the caller; null for a name that was not offered.</summary>
    private static async Task<AssistantToolResult?> RunAsync(BetaToolUseBlock use, AssistantModelRequest request, CancellationToken cancellationToken)
    {
        var tool = request.Tools.FirstOrDefault(t => t.Name == use.Name);
        if (tool == null) return null;

        string? search = null;
        if (tool.TakesSearch && use.Input.TryGetValue(SearchProperty, out var value) && value.ValueKind == JsonValueKind.String)
        {
            search = value.GetString()?.Trim();
            if (string.IsNullOrEmpty(search)) search = null;
            else if (search.Length > AssistantLimits.MaxSearchLength) search = search[..AssistantLimits.MaxSearchLength];
        }
        return await request.RunTool(tool.Topic, search, cancellationToken);
    }

    /// <summary>The earlier messages (alternating, starting with the person) and the question.</summary>
    private static List<BetaMessageParam> Conversation(AssistantModelRequest request)
    {
        var turns = new List<(bool FromUser, string Text)>();
        foreach (var turn in request.History.Append(new(true, request.Question)))
        {
            if (turns.Count == 0 && !turn.FromUser) continue;
            if (turns.Count > 0 && turns[^1].FromUser == turn.FromUser) turns[^1] = (turn.FromUser, turns[^1].Text + "\n\n" + turn.Text);
            else turns.Add((turn.FromUser, turn.Text));
        }
        return turns.Select(t => t.FromUser
            ? (BetaMessageParam)new BetaUserMessageParam { Content = t.Text }
            : new BetaAssistantMessageParam { Content = t.Text }).ToList();
    }

    /// <summary>The response's blocks as the next request's assistant message; thinking blocks go back unchanged.</summary>
    private static List<BetaContentBlockParam> Echo(BetaMessage response)
    {
        var blocks = new List<BetaContentBlockParam>();
        foreach (var block in response.Content)
        {
            if (block.TryPickText(out var text)) blocks.Add(new BetaTextBlockParam { Text = text.Text });
            else if (block.TryPickThinking(out var thinking)) blocks.Add(new BetaThinkingBlockParam { Thinking = thinking.Thinking, Signature = thinking.Signature });
            else if (block.TryPickRedactedThinking(out var redacted)) blocks.Add(new BetaRedactedThinkingBlockParam { Data = redacted.Data });
            else if (block.TryPickToolUse(out var use)) blocks.Add(new BetaToolUseBlockParam { ID = use.ID, Name = use.Name, Input = use.Input });
        }
        return blocks;
    }

    private static BetaToolUnion ToolOf(AssistantToolInfo tool) => new BetaTool
    {
        Name = tool.Name,
        Description = tool.Description,
        InputSchema = new()
        {
            Properties = tool.TakesSearch
                ? new Dictionary<string, JsonElement>
                {
                    [SearchProperty] = JsonSerializer.SerializeToElement(new { type = "string", description = AiMessages.ToolPoliciesSearch })
                }
                : new Dictionary<string, JsonElement>(),
            Required = []
        }
    };

    private static Effort EffortOf(string effort) => effort.Trim().ToLowerInvariant() switch
    {
        "medium" => Effort.Medium,
        "high" => Effort.High,
        _ => Effort.Low
    };
}
