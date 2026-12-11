using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>A page of the company's offers.</summary>
public record GetOffersQuery : PagedQueryBase, IRequest<ApiResponse<OfferPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public Guid? CompanyId { get; init; }

    /// <summary>One status (<c>Sent</c> means still answerable, <c>Expired</c> means the link lapsed).</summary>
    public OfferStatus? Status { get; init; }
}
