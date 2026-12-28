using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>One trip of an asset to repair.</summary>
public record AssetRepairDto(Guid Id, DateOnly SentDate, string Issue, string? Vendor, DateOnly? ReturnedDate, decimal? Cost,
    AssetRepairOutcome? Outcome, string? ReturnNotes)
{
    /// <summary>Maps a repair.</summary>
    public static AssetRepairDto From(AssetRepair r) => new(r.Uuid, r.SentDate, r.Issue, r.Vendor, r.ReturnedDate, r.Cost, r.Outcome, r.ReturnNotes);
}
