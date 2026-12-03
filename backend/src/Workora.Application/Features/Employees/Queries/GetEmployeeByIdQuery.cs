using AutoMapper;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Queries;

/// <summary>
/// Query to retrieve full profile details for a single employee.
/// </summary>
public record GetEmployeeByIdQuery(int Id) : IRequest<ApiResponse<EmployeeDetailDto>>;
