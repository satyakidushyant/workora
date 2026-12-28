using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Queries;

/// <summary>
/// Query to retrieve an employee's historical transitions and events.
/// </summary>
public record GetEmployeeEmploymentHistoryQuery(Guid Id) : IRequest<ApiResponse<IReadOnlyList<EmploymentHistoryDto>>>;
