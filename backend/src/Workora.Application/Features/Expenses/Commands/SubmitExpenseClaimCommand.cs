using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Commands;

/// <summary>The signed-in employee submits a claim, optionally with a receipt.</summary>
public record SubmitExpenseClaimCommand(
    ExpenseCategory Category,
    DateOnly ExpenseDate,
    decimal Amount,
    string? MerchantName,
    string Description,
    UploadedFile? Receipt) : IRequest<ApiResponse<ExpenseClaimDto>>;
