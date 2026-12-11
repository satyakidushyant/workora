namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>A colleague's coming birthday. Only the next date is sent, never the birth year or age.</summary>
/// <param name="EmployeeUuid">The employee.</param>
/// <param name="Name">Full name.</param>
/// <param name="Designation">Designation title.</param>
/// <param name="PhotoUrl">Profile photo; null, as employees have no photo yet.</param>
/// <param name="Date">The next birthday (29 February falls on 28 February outside leap years).</param>
/// <param name="DaysAway">Days from today; 0 is today.</param>
/// <param name="IsToday">Whether it is today.</param>
public sealed record BirthdayDto(Guid EmployeeUuid, string Name, string? Designation, string? PhotoUrl, DateOnly Date, int DaysAway, bool IsToday);
