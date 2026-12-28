namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// Request payload for submitting a leave application.
/// </summary>
public record ApplyLeaveRequestDto(
    Guid LeaveTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal DaysCount,
    string Reason);
