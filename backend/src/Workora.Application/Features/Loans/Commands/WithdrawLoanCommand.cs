using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>
/// The signed-in employee withdraws a loan request while it still waits for a decision (FR-APPR.3).
/// </summary>
/// <param name="Id">The request ID; it must be the employee's own.</param>
public sealed record WithdrawLoanCommand(Guid Id) : IRequest<ApiResponse<LoanDto>>;
