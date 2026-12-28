using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// One employee's payslip for a payroll run.
/// </summary>
public record PayslipDto(
    int Id,
    Guid Uuid,
    int PayrollRunId,
    int PeriodMonth,
    int PeriodYear,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    decimal GrossSalary,
    decimal TotalDeductions,
    decimal NetSalary,
    PaymentStatus PaymentStatus,
    DateTimeOffset? PaymentDate,
    IReadOnlyList<PayslipItemDto> Items,
    DateTimeOffset CreatedAt,
    decimal? PaidDays = null,
    decimal? LopDays = null,
    bool IsOffCycle = false);
