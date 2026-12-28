namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>
/// Upcoming leave entry on dashboard calendar.
/// </summary>
public record UpcomingLeaveDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string LeaveTypeName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalDays);
