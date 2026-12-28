using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>Sends a calculated run back with a reason: its signatures are cleared and the payroll team is told.</summary>
/// <param name="Id">The run.</param>
/// <param name="Reason">Why.</param>
public sealed record SendBackPayrollRunCommand(Guid Id, string Reason) : IRequest<ApiResponse<PayrollRunApprovalsDto>>, IPayrollRunCommand
{
    /// <inheritdoc />
    Guid IPayrollRunCommand.LockedRunId => Id;
}
