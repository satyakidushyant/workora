namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>Body for ending an employee's roster.</summary>
/// <param name="EndDate">The last day on the roster.</param>
public record EndEmployeeRosterRequest(DateOnly EndDate);
