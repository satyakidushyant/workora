using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Cancels a payroll run that has not been paid. The month can then be run again.
/// </summary>
/// <param name="Id">The payroll run id.</param>
public record CancelPayrollRunCommand(Guid Id) : IRequest<ApiResponse<PayrollRunDto>>, IPayrollRunCommand
{
    /// <inheritdoc />
    Guid IPayrollRunCommand.LockedRunId => Id;
}
