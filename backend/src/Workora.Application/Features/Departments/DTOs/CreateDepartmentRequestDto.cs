namespace Workora.Application.Features.Departments.DTOs;

/// <summary>
/// Request payload for creating a department.
/// </summary>
public record CreateDepartmentRequestDto(
    Guid CompanyId,
    string Code,
    string Name,
    Guid? HeadEmployeeId,
    Guid? ParentDepartmentId);
