namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>A month's days counted by what they show.</summary>
/// <param name="Present">Days present (on time or late).</param>
/// <param name="Late">Of the days present, those checked in late.</param>
/// <param name="HalfDay">Half days.</param>
/// <param name="Absent">Absent days.</param>
/// <param name="Leave">Days on approved leave.</param>
/// <param name="Field">Days out on a field visit with no attendance record.</param>
/// <param name="Holiday">Holidays.</param>
/// <param name="WeeklyOff">Weekly days off.</param>
public sealed record AttendanceCalendarTotalsDto(int Present, int Late, int HalfDay, int Absent, int Leave, int Field, int Holiday, int WeeklyOff);
