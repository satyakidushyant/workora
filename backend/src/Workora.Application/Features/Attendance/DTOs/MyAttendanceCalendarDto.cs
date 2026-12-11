namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>The signed-in employee's attendance month, one entry per day.</summary>
/// <param name="Year">The year.</param>
/// <param name="Month">The month (1-12).</param>
/// <param name="Totals">Days counted by what they show.</param>
/// <param name="Days">Every day of the month, in order.</param>
public sealed record MyAttendanceCalendarDto(int Year, int Month, AttendanceCalendarTotalsDto Totals, List<AttendanceCalendarDayDto> Days);
