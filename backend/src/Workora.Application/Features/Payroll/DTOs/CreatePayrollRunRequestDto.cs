namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// Request payload for creating / executing a payroll run.
/// </summary>
public record CreatePayrollRunRequestDto(
    Guid CompanyId,
    int PeriodMonth,
    int PeriodYear,
    Guid? BranchId = null);
