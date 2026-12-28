using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to approve a calculated payroll run.
/// </summary>
public record ApprovePayrollRunCommand(Guid Id) : IRequest<ApiResponse<PayrollRunDto>>, IPayrollRunCommand
{
    /// <inheritdoc />
    Guid IPayrollRunCommand.LockedRunId => Id;
}
