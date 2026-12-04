using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Domain.Enums;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>
/// An external model that answers questions with the assistant's lookups (Claude). Off unless configured; when off, or when it fails,
/// the built-in matching answers instead.
/// </summary>
public interface IAssistantModel
{
    /// <summary>True when a model is configured.</summary>
    bool IsEnabled { get; }

    /// <summary>Answers a question; null when the model gave no usable answer.</summary>
    Task<AssistantModelReply?> AskAsync(AssistantModelRequest request, CancellationToken cancellationToken);
}

/// <summary>A question for the model.</summary>
/// <param name="Question">The question.</param>
/// <param name="History">Earlier messages, oldest first.</param>
/// <param name="Tools">The lookups the caller may use; the only ones offered to the model.</param>
/// <param name="Today">Today's date for the caller.</param>
/// <param name="RunTool">Runs a lookup as the caller.</param>
public record AssistantModelRequest(string Question, IReadOnlyList<AssistantTurnDto> History, IReadOnlyList<AssistantToolInfo> Tools, DateOnly Today,
    Func<AssistantTopic, string?, CancellationToken, Task<AssistantToolResult>> RunTool);

/// <summary>The model's answer.</summary>
/// <param name="Text">The answer text.</param>
/// <param name="Lookups">The lookups it made, in order.</param>
public record AssistantModelReply(string Text, IReadOnlyList<AssistantToolResult> Lookups);
