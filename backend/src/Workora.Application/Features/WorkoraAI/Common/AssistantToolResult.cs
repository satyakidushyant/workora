using Workora.Application.Features.WorkoraAI.DTOs;
using Workora.Domain.Enums;

namespace Workora.Application.Features.WorkoraAI.Common;

/// <summary>What a lookup found: an answer text and the figures behind it.</summary>
/// <param name="Topic">The topic looked up.</param>
/// <param name="Found">False when the caller may not see it or it could not be read; the reply then says why.</param>
/// <param name="Reply">The answer text.</param>
/// <param name="Facts">The figures.</param>
public record AssistantToolResult(AssistantTopic Topic, bool Found, string Reply, IReadOnlyList<AssistantFactDto> Facts)
{
    /// <summary>A lookup that found nothing to show, with the reason.</summary>
    public static AssistantToolResult Refused(AssistantTopic topic, string reason) => new(topic, false, reason, []);
}
