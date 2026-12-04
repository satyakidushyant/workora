using MediatR;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.WorkoraAI.Commands;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Application.Features.WorkoraAI.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.WorkoraAI.Handlers;

/// <summary>Handler for the AI assistant: what the caller may ask, and answers.</summary>
public class AssistantHandlers :
    IRequestHandler<GetAssistantOptionsQuery, ApiResponse<AssistantOptionsDto>>,
    IRequestHandler<AskAssistantCommand, ApiResponse<AssistantAnswerDto>>
{
    private readonly IAssistantTools _tools;
    private readonly IAssistantModel _model;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<AssistantHandlers> _logger;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AssistantHandlers(IAssistantTools tools, IAssistantModel model, IDateTimeProvider clock, ILogger<AssistantHandlers> logger)
    {
        _tools = tools;
        _model = model;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssistantOptionsDto>> Handle(GetAssistantOptionsQuery request, CancellationToken cancellationToken)
    {
        var tools = await _tools.AvailableAsync(cancellationToken);
        return ApiResponse<AssistantOptionsDto>.Success(new AssistantOptionsDto(tools.Select(t => t.Topic).ToList(), _model.IsEnabled));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssistantAnswerDto>> Handle(AskAssistantCommand request, CancellationToken cancellationToken)
    {
        var question = request.Question.Trim();
        var tools = await _tools.AvailableAsync(cancellationToken);

        if (_model.IsEnabled)
        {
            var answer = await AskModelAsync(question, request.History ?? [], tools, cancellationToken);
            if (answer != null) return ApiResponse<AssistantAnswerDto>.Success(answer);
        }

        var match = AssistantIntentMatcher.Match(question);
        if (match.Topic is not { } topic)
        {
            return ApiResponse<AssistantAnswerDto>.Success(
                new AssistantAnswerDto(match.IsHelp ? AiMessages.Help : AiMessages.NotUnderstood, null, AssistantSource.BuiltIn, []));
        }

        var result = await _tools.RunAsync(topic, match.Search, cancellationToken);
        return ApiResponse<AssistantAnswerDto>.Success(new AssistantAnswerDto(result.Reply, topic, AssistantSource.BuiltIn, result.Facts));
    }

    /// <summary>Asks Claude, offering only the caller's lookups; null (built-in matching answers) when it fails or gives no answer.</summary>
    private async Task<AssistantAnswerDto?> AskModelAsync(string question, IReadOnlyList<AssistantTurnDto> history, IReadOnlyList<AssistantToolInfo> tools,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(AssistantAnswers.ShownOffset).DateTime);
        try
        {
            var reply = await _model.AskAsync(new AssistantModelRequest(question, history, tools, today,
                (topic, search, ct) => tools.Any(t => t.Topic == topic)
                    ? _tools.RunAsync(topic, search, ct)
                    : Task.FromResult(AssistantToolResult.Refused(topic, AiMessages.TopicNotAllowed))), cancellationToken);
            if (reply == null || string.IsNullOrWhiteSpace(reply.Text)) return null;

            // The figures are shown when the answer rests on one lookup.
            var found = reply.Lookups.Where(l => l.Found).GroupBy(l => l.Topic).Select(g => g.Last()).ToList();
            var single = found.Count == 1 ? found[0] : null;
            return new AssistantAnswerDto(reply.Text.Trim(), single?.Topic, AssistantSource.Claude, single?.Facts ?? []);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, "The AI model failed; built-in matching answers instead.");
            return null;
        }
    }
}
