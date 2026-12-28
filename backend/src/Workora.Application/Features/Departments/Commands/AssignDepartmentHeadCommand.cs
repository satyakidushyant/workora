using MediatR;
using Workora.Application.Features.Departments.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Commands;

/// <summary>
/// Command to assign or change a department head.
/// </summary>
public record AssignDepartmentHeadCommand(Guid Id, Guid? HeadEmployeeId) : IRequest<ApiResponse<DepartmentDto>>;
