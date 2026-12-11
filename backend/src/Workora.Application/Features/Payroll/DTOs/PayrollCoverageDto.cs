namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// How a month of the active company is covered by regular payroll runs (FR-28.1). Cancelled runs are left out.
/// </summary>
/// <param name="Year">The year.</param>
/// <param name="Month">The month (1-12).</param>
/// <param name="Mode"><c>none</c> (no run yet), <c>company</c> (one company-wide run) or <c>branches</c> (run branch by branch).</param>
/// <param name="CompanyRun">The company-wide run, when the month has one.</param>
/// <param name="Branches">The company's active branches (and any branch with a run in the month), by name.</param>
/// <param name="EmployeesWithoutBranch">People employed in the month who are in no active branch, so only a company-wide run pays them.</param>
public sealed record PayrollCoverageDto(
    int Year,
    int Month,
    string Mode,
    PayrollCoverageRunDto? CompanyRun,
    IReadOnlyList<PayrollCoverageBranchDto> Branches,
    int EmployeesWithoutBranch);
