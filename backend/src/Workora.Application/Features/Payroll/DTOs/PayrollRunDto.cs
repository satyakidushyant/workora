using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// A payroll run without its payslips.
/// </summary>
public record PayrollRunDto(
    int Id,
    Guid Uuid,
    int CompanyId,
    int PeriodMonth,
    int PeriodYear,
    PayrollStatus Status,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalNetPay,
    int TotalEmployees,
    DateTimeOffset? ProcessedAt,
    int? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? DisbursedAt,
    DateTimeOffset CreatedAt,
    PayrollRunType RunType = PayrollRunType.Regular,
    string? Reason = null)
{
    /// <summary>
    /// Employees employed in the month who got no payslip because no salary is assigned (only set right after a calculation).
    /// </summary>
    public int? EmployeesWithoutSalary { get; init; }
}
