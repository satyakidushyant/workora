namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>An employee's day in the roster grid.</summary>
/// <param name="Date">The day.</param>
/// <param name="Kind">"shift", "off" (a day off, shift fields still set when a shift is assigned) or "none".</param>
/// <param name="ShiftId">The uuid of the shift assigned that day.</param>
/// <param name="ShiftCode">The shift's code.</param>
/// <param name="ShiftName">The shift's name.</param>
public record RosterGridCellDto(DateOnly Date, string Kind, Guid? ShiftId, string? ShiftCode, string? ShiftName);
