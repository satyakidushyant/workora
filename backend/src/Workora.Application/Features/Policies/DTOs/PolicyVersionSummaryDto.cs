using Workora.Domain.Entities;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A published version in a policy's history, without its text.</summary>
public record PolicyVersionSummaryDto(Guid Id, int Number, string? ChangeNote, DateOnly EffectiveDate, string? PublishedByName, DateTimeOffset? PublishedAt,
    string? FileName)
{
    /// <summary>Maps a version.</summary>
    public static PolicyVersionSummaryDto From(PolicyVersion v) =>
        new(v.Uuid, v.Number, v.ChangeNote, v.EffectiveDate, v.PublishedByName, v.PublishedAt, v.FileName);
}
