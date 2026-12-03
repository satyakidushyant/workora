using AutoMapper;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Queries;

/// <summary>
/// Query to retrieve an employee's direct reporting subordinates.
/// </summary>
public record GetEmployeeDirectReportsQuery(int Id) : IRequest<ApiResponse<IReadOnlyList<EmployeeDto>>>;
