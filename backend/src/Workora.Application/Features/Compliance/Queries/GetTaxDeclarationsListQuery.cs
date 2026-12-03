using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Lists a company's declarations for a tax year.
/// </summary>
public record GetTaxDeclarationsListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<TaxDeclarationDto>>>
{
    /// <summary>Company to list (defaults to the active company).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Tax year by its starting year (defaults to the current one).</summary>
    public int? FinancialYear { get; init; }

    /// <summary>Optional status filter.</summary>
    public TaxDeclarationStatus? Status { get; init; }
}
