namespace Workora.Application.Features.Departments.DTOs;

/// <summary>
/// Request payload for assigning a department head.
/// </summary>
public record AssignDepartmentHeadRequestDto(
    Guid? HeadEmployeeId);
