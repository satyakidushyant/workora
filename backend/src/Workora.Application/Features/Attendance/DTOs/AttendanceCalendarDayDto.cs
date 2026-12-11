namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>One day of an employee's attendance calendar.</summary>
/// <param name="Date">The day.</param>
/// <param name="Status">"present", "halfDay", "absent", "leave", "holiday", "weeklyOff", "field" or "none".</param>
/// <param name="CheckIn">Check-in time on the branch's clock ("09:46"), when there is one.</param>
/// <param name="CheckOut">Check-out time on the branch's clock, when there is one.</param>
/// <param name="WorkedMinutes">Minutes worked, once checked out.</param>
/// <param name="IsLate">Whether the employee checked in late on a day worked.</param>
/// <param name="HolidayName">The holiday that day, if any.</param>
/// <param name="LeaveTypeName">The approved leave covering the day, if any.</param>
/// <param name="IsToday">Whether it is today on the branch's clock.</param>
/// <param name="IsFuture">Whether it is after today.</param>
public sealed record AttendanceCalendarDayDto(DateOnly Date, string Status, string? CheckIn, string? CheckOut, int? WorkedMinutes, bool IsLate,
    string? HolidayName, string? LeaveTypeName, bool IsToday, bool IsFuture);
