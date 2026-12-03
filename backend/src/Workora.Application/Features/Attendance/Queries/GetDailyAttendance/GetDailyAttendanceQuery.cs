using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries.GetDailyAttendance;

/// <summary>
/// Every employee of the company employed on <see cref="Date"/>, with their attendance that day.
/// </summary>
public record GetDailyAttendanceQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<DailyAttendanceRowDto>>>
{
    /// <summary>The day to show.</summary>
    public DateOnly Date { get; init; }

    /// <summary>Optional department filter.</summary>
    public int? DepartmentId { get; init; }

    /// <summary>Company to show; the active company when omitted or not allowed.</summary>
    public int? CompanyId { get; init; }
}
