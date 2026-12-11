using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>The signed-in employee's own attendance month: every day with what it shows, and the totals.</summary>
/// <param name="Year">The year (2000-2100).</param>
/// <param name="Month">The month (1-12).</param>
public sealed record GetMyAttendanceCalendarQuery(int Year, int Month) : IRequest<ApiResponse<MyAttendanceCalendarDto>>;
