namespace Workora.Application.Features.Assets.DTOs;

/// <summary>How many assets are in each status.</summary>
public record AssetCountsDto(int Available, int Assigned, int InRepair, int Retired);
