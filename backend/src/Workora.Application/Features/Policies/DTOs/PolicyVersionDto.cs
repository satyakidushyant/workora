using Workora.Domain.Entities;

namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A version of a policy with its text and file details.</summary>
public record PolicyVersionDto(Guid Id, int Number, bool IsPublished, string? Content, string? FileName, long? FileSizeBytes, string? ChangeNote,
    DateOnly EffectiveDate, string? PublishedByName, DateTimeOffset? PublishedAt)
{
    /// <summary>Maps a version.</summary>
    public static PolicyVersionDto From(PolicyVersion v) =>
        new(v.Uuid, v.Number, v.IsPublished, v.Content, v.FileName, v.FileSizeBytes, v.ChangeNote, v.EffectiveDate, v.PublishedByName, v.PublishedAt);
}
