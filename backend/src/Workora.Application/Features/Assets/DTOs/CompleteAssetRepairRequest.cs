namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Body of bringing an asset back from repair.</summary>
public record CompleteAssetRepairRequest(DateOnly ReturnedDate, string? Vendor, decimal? Cost, string? Notes);
