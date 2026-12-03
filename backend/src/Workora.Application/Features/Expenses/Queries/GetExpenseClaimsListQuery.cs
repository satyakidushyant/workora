using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Queries;

/// <summary>Lists claims: all of the company's for finance, the direct reports' for managers.</summary>
public record GetExpenseClaimsListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<ExpenseClaimDto>>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public ExpenseStatus? Status { get; init; }

    /// <summary>Optional category filter.</summary>
    public ExpenseCategory? Category { get; init; }
}
