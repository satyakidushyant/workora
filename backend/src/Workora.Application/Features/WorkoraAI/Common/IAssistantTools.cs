using Workora.Domain.Enums;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>Runs the assistant's lookups as the caller, through the same handlers and checks as the API (FR-36.4).</summary>
public interface IAssistantTools
{
    /// <summary>The lookups the company's plan and the caller's permissions allow.</summary>
    Task<IReadOnlyList<AssistantToolInfo>> AvailableAsync(CancellationToken cancellationToken);

    /// <summary>Runs one lookup; refused when the plan or the caller's permissions do not allow it.</summary>
    Task<AssistantToolResult> RunAsync(AssistantTopic topic, string? search, CancellationToken cancellationToken);
}
