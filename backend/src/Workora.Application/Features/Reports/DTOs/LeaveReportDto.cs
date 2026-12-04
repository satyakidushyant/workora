namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Leave of a year.</summary>
/// <param name="Employees">People who took approved leave.</param>
/// <param name="Rate">Taken over allocated, in per cent; null when nothing was allocated.</param>
public sealed record LeaveReportDto(
    ReportScopeDto Scope,
    int Year,
    decimal Allocated,
    decimal Taken,
    decimal Pending,
    int Employees,
    decimal? Rate,
    IReadOnlyList<LeaveTypeUsageDto> ByType,
    IReadOnlyList<LeaveGroupDto> ByDepartment,
    IReadOnlyList<LeaveGroupDto> ByCompany,
    IReadOnlyList<LeaveMonthDto> ByMonth);
