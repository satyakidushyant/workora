using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to disburse an approved payroll run.
/// </summary>
public record DisbursePayrollRunCommand(Guid Id) : IRequest<ApiResponse<PayrollRunDto>>, IPayrollRunCommand
{
    /// <inheritdoc />
    Guid IPayrollRunCommand.LockedRunId => Id;
}
