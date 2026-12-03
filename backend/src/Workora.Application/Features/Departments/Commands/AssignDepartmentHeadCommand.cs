using AutoMapper;
using MediatR;
using Workora.Application.Features.Departments.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Departments.Commands;

/// <summary>
/// Command to assign or change a department head.
/// </summary>
public record AssignDepartmentHeadCommand(int Id, int? HeadEmployeeId) : IRequest<ApiResponse<DepartmentDto>>;
