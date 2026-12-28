using MediatR;
using Workora.Application.Features.Departments.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Commands;

/// <summary>
/// Command to create a new organizational department.
/// </summary>
public record CreateDepartmentCommand(
    Guid CompanyId,
    string Code,
    string Name,
    Guid? HeadEmployeeId,
    Guid? ParentDepartmentId) : IRequest<ApiResponse<DepartmentDto>>;
