namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Request payload for transfer / promotion of an employee.
/// </summary>
public record TransferEmployeeRequestDto(
    Guid DepartmentId,
    Guid DesignationId,
    Guid BranchId,
    int? ManagerId,
    string? Notes);
