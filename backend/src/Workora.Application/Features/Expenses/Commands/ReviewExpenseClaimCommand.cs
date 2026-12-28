using MediatR;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Commands;

/// <summary>A reviewer acts on a claim.</summary>
public record ReviewExpenseClaimCommand(Guid Id, ExpenseReviewAction Action, string? Reason) : IRequest<ApiResponse<ExpenseClaimDto>>;
