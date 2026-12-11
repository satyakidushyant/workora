namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>A month of shifts and days off for the company's current employees.</summary>
/// <param name="Year">The year.</param>
/// <param name="Month">The month.</param>
/// <param name="Days">The days of the month.</param>
/// <param name="Employees">The employees, by name.</param>
public record RosterGridDto(int Year, int Month, List<RosterGridDayDto> Days, List<RosterGridEmployeeDto> Employees);
