using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// A payroll run without its payslips.
/// </summary>
/// <remarks>
/// <c>BranchId</c> and <c>BranchName</c> name the branch a regular run pays; both are null for a company-wide run (FR-28.1).
/// </remarks>
public record PayrollRunDto(
    int Id,
    Guid Uuid,
    Guid CompanyId,
    int PeriodMonth,
    int PeriodYear,
    PayrollStatus Status,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalNetPay,
    int TotalEmployees,
    DateTimeOffset? ProcessedAt,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? DisbursedAt,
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
}
