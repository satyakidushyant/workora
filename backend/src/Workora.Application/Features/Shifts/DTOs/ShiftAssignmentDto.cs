namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>
/// Data transfer object for active employee shift assignment.
/// </summary>
public record ShiftAssignmentDto(
    Guid Id,
    Guid EmployeeId,
    Guid ShiftId,
    string ShiftName,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive);
