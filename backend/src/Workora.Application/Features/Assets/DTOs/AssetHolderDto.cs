namespace Workora.Application.Features.Assets.DTOs;

/// <summary>Who has an asset now.</summary>
public record AssetHolderDto(Guid EmployeeId, string EmployeeCode, string EmployeeName, DateOnly Since);
