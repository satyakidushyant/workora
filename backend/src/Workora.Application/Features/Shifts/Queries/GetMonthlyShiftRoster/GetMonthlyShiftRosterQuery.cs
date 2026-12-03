using MediatR;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Queries.GetMonthlyShiftRoster;

/// <summary>
/// Shift assignments of the company's employees that overlap a calendar month.
/// </summary>
/// <param name="CompanyId">Company to show; the active company when omitted or not allowed.</param>
/// <param name="Month">Calendar month (1-12).</param>
/// <param name="Year">Calendar year.</param>
public record GetMonthlyShiftRosterQuery(int? CompanyId, int Month, int Year) : IRequest<ApiResponse<IReadOnlyList<EmployeeRosterDto>>>;
