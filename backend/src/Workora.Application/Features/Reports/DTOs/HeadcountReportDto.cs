namespace Workora.Application.Features.Reports.DTOs;

/// <summary>People in place today, by group, and the last 12 months.</summary>
public sealed record HeadcountReportDto(
    ReportScopeDto Scope,
    DateOnly AsOf,
    int Total,
    int JoinedThisMonth,
    int LeftThisMonth,
    IReadOnlyList<CountItemDto> ByStatus,
    IReadOnlyList<CountItemDto> ByDepartment,
    IReadOnlyList<CountItemDto> ByBranch,
    IReadOnlyList<CountItemDto> ByGender,
    IReadOnlyList<CountItemDto> ByEmploymentType,
    IReadOnlyList<CountItemDto> ByCompany,
    IReadOnlyList<HeadcountMonthDto> Trend);
