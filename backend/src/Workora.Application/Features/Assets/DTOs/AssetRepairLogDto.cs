namespace Workora.Application.Features.Assets.DTOs;

/// <summary>The company's repair log: the repairs asked for, how many are still open and what the listed ones cost.</summary>
public record AssetRepairLogDto(IReadOnlyList<AssetRepairLogItemDto> Items, int OpenCount, decimal TotalCost);
