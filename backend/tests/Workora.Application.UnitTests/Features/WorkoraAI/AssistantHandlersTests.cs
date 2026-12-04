using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Application.Features.WorkoraAI.Handlers;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.WorkoraAI;

public class AssistantHandlersTests
{
    private readonly Mock<IAssistantTools> _tools = new();
    private readonly Mock<IAssistantModel> _model = new();
    private readonly Mock<IDateTimeProvider> _clock = new();

    public AssistantHandlersTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero));
        _tools.Setup(t => t.AvailableAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([AssistantToolInfo.Of(AssistantTopic.LeaveBalance)]);
        _tools.Setup(t => t.RunAsync(AssistantTopic.LeaveBalance, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantToolResult(AssistantTopic.LeaveBalance, true, "Here is your leave for 2026.", [new AssistantFactDto("Casual", "8 of 12 days left")]));
    }

    private AssistantHandlers Handler() => new(_tools.Object, _model.Object, _clock.Object, NullLogger<AssistantHandlers>.Instance);

    [Fact]
    public async Task Without_claude_built_in_matching_answers_from_the_lookup()
    {
        var answer = (await Handler().Handle(new AskAssistantCommand("How many leaves do I have left?"), CancellationToken.None)).Data!;

        answer.Should().BeEquivalentTo(new AssistantAnswerDto("Here is your leave for 2026.", AssistantTopic.LeaveBalance, AssistantSource.BuiltIn,
            [new AssistantFactDto("Casual", "8 of 12 days left")]));
        _model.Verify(m => m.AskAsync(It.IsAny<AssistantModelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task An_unmatched_question_gets_what_the_assistant_can_do()
    {
        var answer = (await Handler().Handle(new AskAssistantCommand("Write me a poem"), CancellationToken.None)).Data!;
        answer.Reply.Should().Be(AiMessages.NotUnderstood);
        answer.Topic.Should().BeNull();
    }

    [Fact]
    public async Task Claude_answers_when_on_and_built_in_matching_answers_when_it_fails()
    {
        _model.Setup(m => m.IsEnabled).Returns(true);
        _model.SetupSequence(m => m.AskAsync(It.IsAny<AssistantModelRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantModelReply("You have 8 casual days left.",
                [new AssistantToolResult(AssistantTopic.LeaveBalance, true, "r", [new AssistantFactDto("Casual", "8 of 12 days left")])]))
            .ThrowsAsync(new HttpRequestException("down"));

        var first = (await Handler().Handle(new AskAssistantCommand("leave?"), CancellationToken.None)).Data!;
        first.Source.Should().Be(AssistantSource.Claude);
        first.Topic.Should().Be(AssistantTopic.LeaveBalance);
        first.Facts.Should().ContainSingle();

        var second = (await Handler().Handle(new AskAssistantCommand("How many leaves do I have left?"), CancellationToken.None)).Data!;
        second.Source.Should().Be(AssistantSource.BuiltIn);
        second.Reply.Should().Be("Here is your leave for 2026.");
    }

    [Fact]
    public async Task Claude_can_only_run_the_callers_lookups()
    {
        _model.Setup(m => m.IsEnabled).Returns(true);
        AssistantToolResult? payslip = null;
        _model.Setup(m => m.AskAsync(It.IsAny<AssistantModelRequest>(), It.IsAny<CancellationToken>()))
            .Returns(async (AssistantModelRequest r, CancellationToken ct) =>
            {
                r.Tools.Select(t => t.Topic).Should().Equal(AssistantTopic.LeaveBalance);
                payslip = await r.RunTool(AssistantTopic.Payslip, null, ct);
                return new AssistantModelReply("No access.", [payslip]);
            });

        var answer = (await Handler().Handle(new AskAssistantCommand("salary?"), CancellationToken.None)).Data!;

        payslip!.Found.Should().BeFalse();
        payslip.Reply.Should().Be(AiMessages.TopicNotAllowed);
        _tools.Verify(t => t.RunAsync(AssistantTopic.Payslip, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        answer.Topic.Should().BeNull("no lookup found anything");
    }
}
