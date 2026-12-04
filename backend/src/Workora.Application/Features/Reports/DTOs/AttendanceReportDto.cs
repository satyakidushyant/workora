namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Attendance of a month.</summary>
public sealed record AttendanceReportDto(
    ReportScopeDto Scope,
    int Year,
    int Month,
    AttendanceGroupDto Total,
    IReadOnlyList<AttendanceGroupDto> ByDepartment,
    IReadOnlyList<AttendanceGroupDto> ByCompany);
