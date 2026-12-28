namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Body of the assign endpoint.</summary>
public record AssignAssetRequest(Guid EmployeeId, DateOnly AssignedDate, string? Notes);
