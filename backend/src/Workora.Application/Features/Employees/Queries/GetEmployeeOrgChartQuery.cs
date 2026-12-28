using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Queries;

/// <summary>
/// Query to retrieve an employee's organizational hierarchy and direct reports.
/// </summary>
public record GetEmployeeOrgChartQuery(Guid Id) : IRequest<ApiResponse<OrgChartNodeDto>>;
