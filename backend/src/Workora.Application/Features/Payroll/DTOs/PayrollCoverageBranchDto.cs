namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>One branch of the company in a month's payroll coverage.</summary>
/// <param name="BranchId">The branch's uuid.</param>
/// <param name="BranchName">The branch's name.</param>
/// <param name="EmployeeCount">The branch's people employed in the month (whom a run for the branch would pay).</param>
/// <param name="Run">The branch's regular run for the month, or null when it has none (cancelled runs are left out).</param>
public sealed record PayrollCoverageBranchDto(Guid BranchId, string BranchName, int EmployeeCount, PayrollCoverageRunDto? Run);
