using Workora.Domain.Entities;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>An asset with every hand-over, newest first.</summary>
public record AssetDetailDto(AssetDto Asset, IReadOnlyList<AssetAssignmentDto> History)
{
    /// <summary>Maps an asset loaded with all its hand-overs.</summary>
    public static AssetDetailDto From(Asset a) => new(AssetDto.From(a),
        a.Assignments.OrderByDescending(x => x.AssignedDate).ThenByDescending(x => x.Id).Select(AssetAssignmentDto.From).ToList());
}
