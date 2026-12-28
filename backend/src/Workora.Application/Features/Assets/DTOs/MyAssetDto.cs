using Workora.Domain.Entities;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>An asset the signed-in employee has or had.</summary>
public record MyAssetDto(Guid AssignmentId, Guid AssetId, string Name, string AssetTag, string? SerialNumber, string Category,
    DateOnly AssignedDate, DateOnly? ReturnedDate, string? Notes, string? ReturnCondition)
{
    /// <summary>Maps a hand-over loaded with its asset.</summary>
    public static MyAssetDto From(AssetAssignment x) => new(x.Uuid, x.Asset.Uuid, x.Asset.Name, x.Asset.AssetTag, x.Asset.SerialNumber,
        x.Asset.Category, x.AssignedDate, x.ReturnedDate, x.Notes, x.ReturnCondition);
}
