using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// A payroll run with its payslips.
/// </summary>
/// <remarks>
/// <c>BranchId</c> and <c>BranchName</c> name the branch a regular run pays; both are null for a company-wide run (FR-28.1).
/// </remarks>
public record PayrollRunDetailDto(
    Guid Id,
    Guid CompanyId,
    int PeriodMonth,
    int PeriodYear,
    PayrollStatus Status,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalNetPay,
    DateTimeOffset? ProcessedAt,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? DisbursedAt,
    IReadOnlyList<PayslipDto> Payslips,
    DateTimeOffset CreatedAt,
    PayrollRunType RunType = PayrollRunType.Regular,
    string? Reason = null,
    Guid? BranchId = null,
    string? BranchName = null)
{
    /// <summary>
    /// Employees employed in the month who got no payslip because no salary is assigned (only set right after a calculation).
    /// </summary>
    public int? EmployeesWithoutSalary { get; init; }

    /// <summary>
    /// Who the 20% rate for a missing PAN is taken from; only while the run waits for approval, so HR can still add the PAN.
    /// </summary>
    public IReadOnlyList<NoPanTaxDto> TaxedWithoutPan { get; init; } = [];
}
