using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Queries;

/// <summary>Lists the active company's loans.</summary>
public record GetLoansListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<LoanDto>>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public LoanStatus? Status { get; init; }
}
