namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Leavers of a year against average headcount (up to today for this year).</summary>
public sealed record AttritionReportDto(
    ReportScopeDto Scope,
    int Year,
    int Opening,
    int Joiners,
    int Leavers,
    int Voluntary,
    int Involuntary,
    int Closing,
    decimal AverageHeadcount,
    decimal Rate,
    IReadOnlyList<AttritionMonthDto> Months,
    IReadOnlyList<AttritionGroupDto> ByDepartment,
    IReadOnlyList<AttritionGroupDto> ByCompany,
    IReadOnlyList<LeaverDto> LeaverList);
