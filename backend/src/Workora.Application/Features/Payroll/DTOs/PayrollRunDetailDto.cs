using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// A payroll run with its payslips.
/// </summary>
public record PayrollRunDetailDto(
    int Id,
    Guid Uuid,
    int CompanyId,
    int PeriodMonth,
    int PeriodYear,
    PayrollStatus Status,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalNetPay,
    DateTimeOffset? ProcessedAt,
    int? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? DisbursedAt,
    IReadOnlyList<PayslipDto> Payslips,
    DateTimeOffset CreatedAt,
    PayrollRunType RunType = PayrollRunType.Regular,
    string? Reason = null)
{
    /// <summary>
    /// Employees employed in the month who got no payslip because no salary is assigned (only set right after a calculation).
    /// </summary>
    public int? EmployeesWithoutSalary { get; init; }
}
