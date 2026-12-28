namespace Workora.Application.Features.Departments.DTOs;

/// <summary>
/// Request payload for updating a department.
/// </summary>
public record UpdateDepartmentRequestDto(
    string Code,
    string Name,
    Guid? HeadEmployeeId,
    Guid? ParentDepartmentId);
