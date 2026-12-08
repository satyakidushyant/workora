using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Makes the active company's payroll approval chain these levels, in order (at most 5); an empty list removes the chain, so one approval
/// approves a run again.
/// </summary>
/// <param name="Levels">The levels, first to sign first.</param>
public sealed record SavePayrollApprovalLevelsCommand(IReadOnlyList<PayrollApprovalLevelInput> Levels) : IRequest<ApiResponse<PayrollApprovalSetupDto>>;
