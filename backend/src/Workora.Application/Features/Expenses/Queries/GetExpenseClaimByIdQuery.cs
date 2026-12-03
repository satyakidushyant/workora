using FluentValidation;
using MediatR;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Queries;

/// <summary>Gets one claim.</summary>
public record GetExpenseClaimByIdQuery(int Id) : IRequest<ApiResponse<ExpenseClaimDto>>;
