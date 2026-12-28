namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>
/// Request payload for assigning a shift to an employee.
/// </summary>
public record AssignShiftRequestDto(
    Guid EmployeeId,
    Guid ShiftId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);
