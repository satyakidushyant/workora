using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>
/// A policy in full: the version in force, the draft (HR only), the published history, the caller's latest acknowledgment and,
/// for HR, how many current employees acknowledged the version in force.
/// </summary>
public record PolicyDetailDto(Guid Id, string Title, PolicyCategory Category, string? Summary, bool RequiresAcknowledgment, PolicyStatus Status,
    PolicyVersionDto? Current, PolicyVersionDto? Draft, IReadOnlyList<PolicyVersionSummaryDto> History,
    DateTimeOffset? MyAcknowledgedAt, int? MyAcknowledgedVersion, int? Acknowledged, int? Audience, PolicyActionsDto Actions)
{
    /// <summary>Maps a policy.</summary>
    public static PolicyDetailDto From(Policy p, bool showDraft, DateTimeOffset? myAcknowledgedAt, int? myAcknowledgedVersion, int? acknowledged, int? audience,
        PolicyActionsDto actions)
    {
        var current = p.Current;
        var draft = showDraft ? p.Draft : null;
        var history = p.Versions.Where(v => v.IsPublished).OrderByDescending(v => v.Number).Select(PolicyVersionSummaryDto.From).ToList();
        return new PolicyDetailDto(p.Uuid, p.Title, p.Category, p.Summary, p.RequiresAcknowledgment, p.Status,
            current == null ? null : PolicyVersionDto.From(current), draft == null ? null : PolicyVersionDto.From(draft), history,
            myAcknowledgedAt, myAcknowledgedVersion, acknowledged, audience, actions);
    }
}
