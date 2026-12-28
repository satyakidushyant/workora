using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>The offer letter behind a link as a PDF (no sign-in); refused once the link has expired or the offer was withdrawn.</summary>
public record DownloadOfferLetterPdfQuery(string Token) : IRequest<ApiResponse<OfferLetterFile>>;

/// <summary>An offer's letter as a PDF for those who handle offers, drafts included.</summary>
public record DownloadOfferPdfQuery(Guid OfferId) : IRequest<ApiResponse<OfferLetterFile>>;
