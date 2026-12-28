using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>Builds an offer's PDF with the issuing company's letterhead and logo.</summary>
internal static class OfferPdf
{
    /// <summary>The PDF of <paramref name="offer"/> (loaded with candidate, posting, department and designation).</summary>
    public static async Task<OfferLetterFile> FileAsync(JobOffer offer, Company? company, ICompanyLogoStore logos, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var letter = OfferLetterDto.From(offer, company, now);
        var issuer = company == null
            ? new PayslipIssuer(letter.CompanyName, null, null, null, null, null, null, null, letter.Currency)
            : CompanyLetterhead.IssuerOf(company) with { Name = letter.CompanyName };
        var logo = await logos.LoadAsync(company?.LogoFileKey, cancellationToken);
        return new OfferLetterFile(new MemoryStream(OfferLetterPdf.Build(letter, issuer, logo)), OfferLetterPdf.FileName(letter), "application/pdf");
    }
}

/// <summary>Handler for <see cref="DownloadOfferPdfQuery"/>: those who may see an offer get its letter, drafts included (FR-14.1).</summary>
public class OfferPdfHandler : IRequestHandler<DownloadOfferPdfQuery, ApiResponse<OfferLetterFile>>
{
    private readonly IRecruitmentRepository _recruitment;
    private readonly IRecruitmentActorResolver _actors;
    private readonly ICompanyRepository _companies;
    private readonly ICompanyLogoStore _logos;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OfferPdfHandler(IRecruitmentRepository recruitment, IRecruitmentActorResolver actors, ICompanyRepository companies, ICompanyLogoStore logos,
        IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _recruitment = recruitment;
        _actors = actors;
        _companies = companies;
        _logos = logos;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferLetterFile>> Handle(DownloadOfferPdfQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var candidateId = await _recruitment.GetCandidateIdOfOfferAsync(await _ids.IdOrNoMatchAsync<JobOffer>(request.OfferId, cancellationToken), cancellationToken);
        var candidate = candidateId == null ? null : await _recruitment.GetCandidateDetailAsync(candidateId.Value, cancellationToken);
        var offer = candidate != null && actor.CanSee(candidate) && actor.SeesOffers ? candidate.Offers.FirstOrDefault(o => o.Uuid == request.OfferId) : null;
        if (offer == null) return ApiResponse<OfferLetterFile>.Fail(RecruitmentMessages.OfferNotFound);

        var company = await _companies.GetByIdAsync(candidate!.CompanyId, cancellationToken);
        return ApiResponse<OfferLetterFile>.Success(await OfferPdf.FileAsync(offer, company, _logos, _clock.UtcNow, cancellationToken));
    }
}
