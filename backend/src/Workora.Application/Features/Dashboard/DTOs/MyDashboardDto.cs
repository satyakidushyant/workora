using Workora.Domain.Enums;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>The employee dashboard (FR-AC.11): the latest payslip and the caller's own requests still waiting.</summary>
public sealed record MyDashboardDto(MyLatestPayslipDto? LatestPayslip, PendingApprovalsDto Pending);

/// <summary>The caller's latest payslip of an approved or disbursed payroll run.</summary>
public sealed record MyLatestPayslipDto(Guid Id, int Year, int Month, decimal GrossPay, decimal Deductions, decimal NetPay, PaymentStatus PaymentStatus);
