using Workora.Domain.Enums;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>What built-in matching made of a question.</summary>
/// <param name="Topic">The topic; null when none matched.</param>
/// <param name="Search">For policies, the words to look for; otherwise null.</param>
/// <param name="IsHelp">True when the question asks what the assistant can do.</param>
public record AssistantMatch(AssistantTopic? Topic, string? Search, bool IsHelp);
