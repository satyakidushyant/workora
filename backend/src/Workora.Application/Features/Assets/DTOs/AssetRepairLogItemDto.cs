using Workora.Domain.Entities;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>A repair in the company's repair log, with its asset.</summary>
public record AssetRepairLogItemDto(Guid AssetId, string AssetTag, string AssetName, string Category, AssetRepairDto Repair)
{
    /// <summary>Maps a repair loaded with its asset.</summary>
    public static AssetRepairLogItemDto From(AssetRepair r) =>
        new(r.Asset.Uuid, r.Asset.AssetTag, r.Asset.Name, r.Asset.Category, AssetRepairDto.From(r));
}
