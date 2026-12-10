using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to initiate and calculate monthly payroll for all eligible employees in a company.
/// </summary>
public record CreatePayrollRunCommand(
    int CompanyId,
    int PeriodMonth,
    int PeriodYear) : IRequest<ApiResponse<PayrollRunDetailDto>>, IPayrollPeriodCommand
{
    /// <inheritdoc />
    int? IPayrollPeriodCommand.LockedCompanyId => CompanyId;
}
