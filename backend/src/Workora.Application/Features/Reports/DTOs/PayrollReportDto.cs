namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Payroll cost of recent months; only approved or paid payroll counts.</summary>
/// <param name="ByDepartment">The latest month, by department.</param>
/// <param name="ByCompany">The whole range, by company.</param>
public sealed record PayrollReportDto(
    ReportScopeDto Scope,
    int Months,
    decimal Gross,
    decimal Deductions,
    decimal Net,
    IReadOnlyList<PayrollPeriodDto> Periods,
    int? LatestYear,
    int? LatestMonth,
    IReadOnlyList<PayrollGroupDto> ByDepartment,
    IReadOnlyList<PayrollGroupDto> ByCompany);
