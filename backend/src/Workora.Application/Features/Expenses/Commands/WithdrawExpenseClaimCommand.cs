using MediatR;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Commands;

/// <summary>
/// The signed-in employee withdraws an expense claim while it still waits for a decision (FR-APPR.3).
/// </summary>
/// <param name="Id">The request ID; it must be the employee's own.</param>
public sealed record WithdrawExpenseClaimCommand(Guid Id) : IRequest<ApiResponse<ExpenseClaimDto>>;
