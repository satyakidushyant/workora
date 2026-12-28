namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>Body for putting employees on a roster.</summary>
/// <param name="EmployeeIds">The employees.</param>
/// <param name="StartDate">The first day on the roster.</param>
/// <param name="StartDay">The cycle day (from 1) worked on the start date.</param>
public record AssignShiftRosterRequest(List<Guid> EmployeeIds, DateOnly StartDate, int StartDay);
