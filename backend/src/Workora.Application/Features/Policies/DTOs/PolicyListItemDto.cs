using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A policy in a list, with the caller's acknowledgment of the version in force and, for HR, how many acknowledged it.</summary>
public record PolicyListItemDto(Guid Id, string Title, PolicyCategory Category, string? Summary, bool RequiresAcknowledgment, PolicyStatus Status,
    int? CurrentVersion, DateOnly? EffectiveDate, DateTimeOffset? PublishedAt, bool HasDraft, DateTimeOffset? MyAcknowledgedAt, bool NeedsMyAcknowledgment,
    int? Acknowledged, int? Audience)
{
    /// <summary>Maps a policy.</summary>
    public static PolicyListItemDto From(Policy p, DateTimeOffset? myAcknowledgedAt, bool needsMyAcknowledgment, int? acknowledged, int? audience)
    {
        var current = p.Current;
        return new PolicyListItemDto(p.Uuid, p.Title, p.Category, p.Summary, p.RequiresAcknowledgment, p.Status,
            current?.Number, current?.EffectiveDate, current?.PublishedAt, p.Draft != null, myAcknowledgedAt, needsMyAcknowledgment, acknowledged, audience);
    }
}
