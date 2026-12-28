using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

using Workora.Application.Features.Companies.Common;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>
/// Handler for the candidate's offer link (no sign-in). The request carries no tenant: the offer found by the token's hash
/// decides the tenant and company (FR-14.2, MT-R-05).
/// </summary>
public class OfferLetterHandlers :
    IRequestHandler<GetOfferLetterQuery, ApiResponse<OfferLetterDto>>,
    IRequestHandler<RespondToOfferCommand, ApiResponse<OfferLetterDto>>,
    IRequestHandler<DownloadOfferLetterPdfQuery, ApiResponse<OfferLetterFile>>
{
    private readonly IRecruitmentRepository _recruitment;
    private readonly ICompanyRepository _companies;
    private readonly ITenantContextSetter _tenantContext;
    private readonly ITokenService _tokens;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyLogoStore _logos;
    private readonly ITenantSnapshotProvider _tenants;
    private readonly INotifier _notifier;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OfferLetterHandlers(IRecruitmentRepository recruitment, ICompanyRepository companies, ITenantContextSetter tenantContext,
        ITokenService tokens, IDateTimeProvider clock, IUnitOfWork unitOfWork, ICompanyLogoStore logos, ITenantSnapshotProvider tenants, INotifier notifier)
    {
        _tenants = tenants;
        _notifier = notifier;
        _logos = logos;
        _recruitment = recruitment;
        _companies = companies;
        _tenantContext = tenantContext;
        _tokens = tokens;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private async Task<JobOffer?> FindAsync(string token, CancellationToken cancellationToken)
    {
        // No tenant is known until the offer is found; the token hash is unique across tenants.
        _tenantContext.SetSystem();
        return await _recruitment.GetOfferByTokenHashAsync(_tokens.HashToken(token.Trim()), cancellationToken);
    }

    /// <summary>Why the link no longer shows the letter (FR-14.1: it works for a limited time), or null while it does.</summary>
    private static string? Closed(JobOffer offer, DateTimeOffset now)
    {
        if (offer.Status == OfferStatus.Withdrawn) return RecruitmentMessages.OfferLetterWithdrawn;
        if (offer.LinkExpiresAt > now) return null;
        return offer.Status == OfferStatus.Sent ? RecruitmentMessages.OfferLinkExpired : RecruitmentMessages.OfferLetterLinkExpired;
    }

    /// <summary>
    /// Tells whoever makes offers in the company about the answer. Nobody is signed in here, so the offer's own organization is made
    /// the active one first; otherwise the people would be looked up across every organization.
    /// </summary>
    private async Task TellAsync(JobOffer offer, CancellationToken cancellationToken)
    {
        var candidate = offer.Candidate;
        var tenant = await _tenants.GetByIdAsync(offer.TenantId, cancellationToken);
        var company = tenant?.Companies.FirstOrDefault(c => c.Id == candidate.CompanyId);
        if (tenant == null || company == null) return;

        _tenantContext.SetTenant(new TenantContextSnapshot(tenant.Id, tenant.Uuid, tenant.Status, company.Id, company.Uuid, new[] { company.Id }));
        var letter = OfferLetterDto.From(offer, null, _clock.UtcNow);
        var position = letter.DesignationTitle ?? letter.JobTitle;
        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Recruitment.Offer, company.Id),
            offer.Status == OfferStatus.Accepted
                ? NotificationTexts.OfferAccepted(candidate.FullName, position, offer.JoiningDate, candidate.Uuid)
                : NotificationTexts.OfferDeclined(candidate.FullName, position, offer.DeclineReason, candidate.Uuid), cancellationToken);
    }

    private async Task<OfferLetterDto> LetterAsync(JobOffer offer, CancellationToken cancellationToken)
    {
        var company = await _companies.GetByIdAsync(offer.Candidate.CompanyId, cancellationToken);
        return OfferLetterDto.From(offer, company, _clock.UtcNow);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferLetterDto>> Handle(GetOfferLetterQuery request, CancellationToken cancellationToken)
    {
        var offer = await FindAsync(request.Token, cancellationToken);
        if (offer == null) return ApiResponse<OfferLetterDto>.Fail(RecruitmentMessages.OfferLinkInvalid);
        return Closed(offer, _clock.UtcNow) is { } reason
            ? ApiResponse<OfferLetterDto>.Fail(reason)
            : ApiResponse<OfferLetterDto>.Success(await LetterAsync(offer, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferLetterFile>> Handle(DownloadOfferLetterPdfQuery request, CancellationToken cancellationToken)
    {
        var offer = await FindAsync(request.Token, cancellationToken);
        if (offer == null) return ApiResponse<OfferLetterFile>.Fail(RecruitmentMessages.OfferLinkInvalid);
        var now = _clock.UtcNow;
        if (Closed(offer, now) is { } reason) return ApiResponse<OfferLetterFile>.Fail(reason);

        var company = await _companies.GetByIdAsync(offer.Candidate.CompanyId, cancellationToken);
        return ApiResponse<OfferLetterFile>.Success(await OfferPdf.FileAsync(offer, company, _logos, now, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferLetterDto>> Handle(RespondToOfferCommand request, CancellationToken cancellationToken)
    {
        var offer = await FindAsync(request.Token, cancellationToken);
        if (offer == null) return ApiResponse<OfferLetterDto>.Fail(RecruitmentMessages.OfferLinkInvalid);
        var now = _clock.UtcNow;
        if (!offer.CanRespondAt(now))
            return ApiResponse<OfferLetterDto>.Fail(offer.Status == OfferStatus.Sent ? RecruitmentMessages.OfferLinkExpired : RecruitmentMessages.OfferAlreadyAnswered);

        var candidate = offer.Candidate;
        string message;
        if (request.Accept)
        {
            offer.Accept(now);
            candidate.AddNote(CandidateNoteKind.Activity, null, candidate.FullName, RecruitmentMessages.AcceptedOffer);
            message = RecruitmentMessages.OfferAccepted;
        }
        else
        {
            candidate.DeclineOffer(offer, request.Reason, now);
            candidate.AddNote(CandidateNoteKind.Activity, null, candidate.FullName, offer.DeclineReason == null
                ? RecruitmentMessages.DeclinedOffer
                : string.Format(RecruitmentMessages.DeclinedOfferFormat, offer.DeclineReason));
            message = RecruitmentMessages.OfferDeclined;
        }

        await TellAsync(offer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OfferLetterDto>.Success(await LetterAsync(offer, cancellationToken), message);
    }
}
