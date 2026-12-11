namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>A day of the roster grid.</summary>
/// <param name="Date">The day.</param>
/// <param name="IsHoliday">Whether it is a company holiday.</param>
/// <param name="HolidayName">The holiday's name.</param>
public record RosterGridDayDto(DateOnly Date, bool IsHoliday, string? HolidayName);
