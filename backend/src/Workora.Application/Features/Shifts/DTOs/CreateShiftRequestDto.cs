namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>
/// Request payload for creating a shift.
/// </summary>
public record CreateShiftRequestDto(
    Guid CompanyId,
    string Name,
    string Code,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool SpansMidnight,
    int GracePeriodMinutes,
    int BreakMinutes,
    Guid? BranchId,
    string? Description,
    decimal? HalfDayHours = null,
    decimal? FullDayHours = null);
