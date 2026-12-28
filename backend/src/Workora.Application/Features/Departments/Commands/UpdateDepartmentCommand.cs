using MediatR;
using Workora.Application.Features.Departments.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Commands;

/// <summary>
/// Command to update an existing department.
/// </summary>
public record UpdateDepartmentCommand(
    Guid Id,
    string Code,
    string Name,
    Guid? HeadEmployeeId,
    Guid? ParentDepartmentId) : IRequest<ApiResponse<DepartmentDto>>;
