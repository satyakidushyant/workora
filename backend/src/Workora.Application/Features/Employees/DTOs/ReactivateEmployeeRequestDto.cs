namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Request payload for reactivating / rehiring an employee.
/// </summary>
public record ReactivateEmployeeRequestDto(
    Guid DepartmentId,
    Guid DesignationId,
    Guid BranchId,
    Guid? ManagerId,
    string? Notes);
