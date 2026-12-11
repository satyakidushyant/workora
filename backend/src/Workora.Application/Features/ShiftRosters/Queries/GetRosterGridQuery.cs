using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Queries;

/// <summary>Each current employee's shift or day off on each day of a month.</summary>
/// <param name="Month">The month (1-12).</param>
/// <param name="Year">The year.</param>
/// <param name="DepartmentId">Only this department, when given.</param>
public record GetRosterGridQuery(int Month, int Year, Guid? DepartmentId) : IRequest<ApiResponse<RosterGridDto>>;
