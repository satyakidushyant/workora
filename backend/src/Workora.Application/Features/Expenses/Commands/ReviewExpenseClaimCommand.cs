using FluentValidation;
using MediatR;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Commands;

/// <summary>A reviewer acts on a claim.</summary>
public record ReviewExpenseClaimCommand(int Id, ExpenseReviewAction Action, string? Reason) : IRequest<ApiResponse<ExpenseClaimDto>>;
