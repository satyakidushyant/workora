using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Adds an off-cycle adjustment run correcting a locked month of the active company (FR-28.6).
/// </summary>
/// <param name="PeriodMonth">The month corrected; its regular payroll must be approved or paid.</param>
/// <param name="PeriodYear">The year of that month.</param>
/// <param name="Reason">Why the correction is made.</param>
/// <param name="Lines">The adjustments; one payslip is made per employee.</param>
public sealed record CreateOffCycleRunCommand(int PeriodMonth, int PeriodYear, string Reason, IReadOnlyList<OffCycleLineInput> Lines)
    : IRequest<ApiResponse<PayrollRunDetailDto>>, IPayrollCompanyCommand
{
    /// <inheritdoc />
    Guid? IPayrollCompanyCommand.LockedCompanyId => null;
}
