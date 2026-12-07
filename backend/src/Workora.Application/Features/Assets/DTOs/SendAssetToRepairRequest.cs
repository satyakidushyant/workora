namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Body of sending an asset for repair.</summary>
public record SendAssetToRepairRequest(DateOnly SentDate, string Issue, string? Vendor);
