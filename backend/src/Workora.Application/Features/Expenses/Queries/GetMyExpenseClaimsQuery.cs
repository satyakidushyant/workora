using FluentValidation;
using MediatR;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Queries;

/// <summary>Gets the signed-in employee's claims.</summary>
public record GetMyExpenseClaimsQuery : IRequest<ApiResponse<IReadOnlyList<ExpenseClaimDto>>>;
