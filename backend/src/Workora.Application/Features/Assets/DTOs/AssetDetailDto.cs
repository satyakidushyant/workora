using Workora.Domain.Entities;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>An asset with every hand-over and every repair, newest first, and what its repairs cost.</summary>
public record AssetDetailDto(AssetDto Asset, IReadOnlyList<AssetAssignmentDto> History, IReadOnlyList<AssetRepairDto> Repairs, decimal RepairCost)
{
    /// <summary>Maps an asset loaded with all its hand-overs and repairs.</summary>
    public static AssetDetailDto From(Asset a) => new(AssetDto.From(a),
        a.Assignments.OrderByDescending(x => x.AssignedDate).ThenByDescending(x => x.Id).Select(AssetAssignmentDto.From).ToList(),
        a.Repairs.OrderByDescending(x => x.SentDate).ThenByDescending(x => x.Id).Select(AssetRepairDto.From).ToList(),
        a.RepairCost);
}
