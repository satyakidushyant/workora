namespace Workora.Application.Features.Assets.DTOs;

/// <summary>A page of assets with the company's counts by status.</summary>
public record AssetPageDto(IReadOnlyList<AssetDto> Items, int TotalCount, int PageNumber, int PageSize, AssetCountsDto Counts);
