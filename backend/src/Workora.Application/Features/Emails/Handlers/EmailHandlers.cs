using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Emails.Commands;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Emails.DTOs;
using Workora.Application.Features.Emails.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Emails.Handlers;

/// <summary>
/// Handler for the active company's email settings, wording and email log (FR-37.2, FR-37.4).
/// </summary>
public class EmailHandlers :
    IRequestHandler<GetEmailSettingsQuery, ApiResponse<EmailSettingsDto>>,
    IRequestHandler<UpdateEmailSettingsCommand, ApiResponse<EmailSettingsDto>>,
    IRequestHandler<SendTestEmailCommand, ApiResponse<OutboundEmailDto>>,
    IRequestHandler<GetEmailTemplatesQuery, ApiResponse<IReadOnlyList<EmailTemplateDto>>>,
    IRequestHandler<UpdateEmailTemplateCommand, ApiResponse<EmailTemplateDto>>,
    IRequestHandler<ResetEmailTemplateCommand, ApiResponse<EmailTemplateDto>>,
    IRequestHandler<PreviewEmailTemplateCommand, ApiResponse<EmailPreviewDto>>,
    IRequestHandler<GetEmailsQuery, ApiResponse<OutboundEmailPageDto>>,
    IRequestHandler<RetryEmailCommand, ApiResponse<OutboundEmailDto>>
{
    private readonly IEmailOutbox _emails;
    private readonly IEmailOutboxRepository _outbox;
    private readonly IEmailTemplateRepository _templates;
    private readonly ISystemSettingRepository _settings;
    private readonly ICompanyRepository _companies;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmailTransport _transport;
    private readonly ITenantContext _tenant;
    private readonly ICompanyLogoStore _logos;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the handler.</summary>
    public EmailHandlers(IEmailOutbox emails, IEmailOutboxRepository outbox, IEmailTemplateRepository templates, ISystemSettingRepository settings,
        ICompanyRepository companies, IUserRepository users, ICurrentUserService currentUser, IEmailTransport transport, ITenantContext tenant,
        IUnitOfWork unitOfWork, IDateTimeProvider clock, ICompanyLogoStore logos)
    {
        _logos = logos;
        _emails = emails;
        _outbox = outbox;
        _templates = templates;
        _settings = settings;
        _companies = companies;
        _users = users;
        _currentUser = currentUser;
        _transport = transport;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private async Task<EmailSettingsDto> SettingsAsync(int companyId, CancellationToken cancellationToken)
    {
        var company = await _companies.GetByIdAsync(companyId, cancellationToken);
        var fromName = (await _settings.GetByKeyAsync(companyId, EmailLimits.FromNameKey, cancellationToken))?.Value;
        var replyTo = (await _settings.GetByKeyAsync(companyId, EmailLimits.ReplyToKey, cancellationToken))?.Value;
        return new EmailSettingsDto(string.IsNullOrWhiteSpace(fromName) ? null : fromName, string.IsNullOrWhiteSpace(replyTo) ? null : replyTo,
            company?.Name ?? EmailLimits.PlatformFromName, string.IsNullOrWhiteSpace(company?.Email) ? null : company!.Email, _transport.Mode);
    }

    private static EmailTemplateDto Template(EmailTemplateDefinition d, EmailTemplate? own) => new(d.Kind, d.Name, d.Description,
        own?.Subject ?? d.Subject, own?.Body ?? d.Body, own != null, d.Subject, d.Body, d.Placeholders.Keys.ToList(), d.NeedsLink, own?.UpdatedAt);

    /// <inheritdoc />
    public async Task<ApiResponse<EmailSettingsDto>> Handle(GetEmailSettingsQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<EmailSettingsDto>.Fail(EmailMessages.NoCompany);
        return ApiResponse<EmailSettingsDto>.Success(await SettingsAsync(companyId, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmailSettingsDto>> Handle(UpdateEmailSettingsCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<EmailSettingsDto>.Fail(EmailMessages.NoCompany);
        await _settings.UpsertSettingAsync(companyId, EmailLimits.FromNameKey, request.FromName?.Trim() ?? string.Empty, null, EmailLimits.SettingsGroup, cancellationToken);
        await _settings.UpsertSettingAsync(companyId, EmailLimits.ReplyToKey, request.ReplyTo?.Trim() ?? string.Empty, null, EmailLimits.SettingsGroup, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<EmailSettingsDto>.Success(await SettingsAsync(companyId, cancellationToken), EmailMessages.SettingsSaved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OutboundEmailDto>> Handle(SendTestEmailCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundEmailDto>.Fail(EmailMessages.NoCompany);
        var me = _currentUser.UserId is Guid uuid ? await _users.GetByUuidAsync(uuid, cancellationToken) : null;
        if (me == null || string.IsNullOrWhiteSpace(me.Email?.Value)) return ApiResponse<OutboundEmailDto>.Fail(EmailMessages.NoAddress);

        var name = $"{me.FirstName} {me.LastName}".Trim();
        var email = await _emails.QueueAsync(new EmailDraft(EmailKind.Test, me.Email.Value, name, companyId,
            new Dictionary<string, string> { ["name"] = name }), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OutboundEmailDto>.Success(OutboundEmailDto.From(email), string.Format(EmailMessages.TestQueuedFormat, me.Email.Value));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmailTemplateDto>>> Handle(GetEmailTemplatesQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<IReadOnlyList<EmailTemplateDto>>.Fail(EmailMessages.NoCompany);
        var own = await _templates.ListAsync(companyId, cancellationToken);
        return ApiResponse<IReadOnlyList<EmailTemplateDto>>.Success(
            EmailTemplateCatalog.Editable.Select(d => Template(d, own.FirstOrDefault(t => t.Kind == d.Kind))).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmailTemplateDto>> Handle(UpdateEmailTemplateCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<EmailTemplateDto>.Fail(EmailMessages.NoCompany);
        var definition = EmailTemplateCatalog.Get(request.Kind);
        var own = await _templates.GetAsync(companyId, request.Kind, cancellationToken);
        if (own == null)
        {
            own = EmailTemplate.Create(companyId, request.Kind, request.Subject, request.Body, _clock.UtcNow);
            await _templates.AddAsync(own, cancellationToken);
        }
        else
        {
            own.Change(request.Subject, request.Body, _clock.UtcNow);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<EmailTemplateDto>.Success(Template(definition, own), EmailMessages.TemplateSaved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmailTemplateDto>> Handle(ResetEmailTemplateCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<EmailTemplateDto>.Fail(EmailMessages.NoCompany);
        var own = await _templates.GetAsync(companyId, request.Kind, cancellationToken);
        if (own != null)
        {
            _templates.Remove(own);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return ApiResponse<EmailTemplateDto>.Success(Template(EmailTemplateCatalog.Get(request.Kind), null), EmailMessages.TemplateReset);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmailPreviewDto>> Handle(PreviewEmailTemplateCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<EmailPreviewDto>.Fail(EmailMessages.NoCompany);
        var definition = EmailTemplateCatalog.Get(request.Kind);
        var values = new Dictionary<string, string>(definition.Placeholders);
        values.Remove("company");
        var rendered = await _emails.RenderAsync(companyId, request.Kind, values, request.Subject, request.Body, cancellationToken);
        var html = rendered.Html;
        if (html.Contains(EmailTemplateCatalog.LogoTag, StringComparison.Ordinal))
        {
            var logo = await _logos.LoadAsync((await _companies.GetByIdAsync(companyId, cancellationToken))?.LogoFileKey, cancellationToken);
            html = html.Replace(EmailTemplateCatalog.LogoTag,
                logo == null ? string.Empty : EmailTemplateCatalog.LogoTag.Replace($"cid:{CompanyLimits.LogoContentId}", logo.DataUri), StringComparison.Ordinal);
        }

        return ApiResponse<EmailPreviewDto>.Success(new EmailPreviewDto(rendered.Subject, html, rendered.Text, rendered.Sender.FromName,
            rendered.Sender.ReplyTo));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OutboundEmailPageDto>> Handle(GetEmailsQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundEmailPageDto>.Fail(EmailMessages.NoCompany);
        var (items, total) = await _outbox.GetPagedAsync(companyId, request.Status, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<OutboundEmailPageDto>.Success(new OutboundEmailPageDto(items.Select(OutboundEmailDto.From).ToList(), total,
            request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OutboundEmailDto>> Handle(RetryEmailCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<OutboundEmailDto>.Fail(EmailMessages.NoCompany);
        var email = await _outbox.GetForCompanyAsync(request.Id, companyId, cancellationToken);
        if (email == null) return ApiResponse<OutboundEmailDto>.Fail(EmailMessages.NotFound);
        if (!email.Retry(_clock.UtcNow)) return ApiResponse<OutboundEmailDto>.Fail(EmailMessages.CannotRetry);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<OutboundEmailDto>.Success(OutboundEmailDto.From(email), EmailMessages.Retried);
    }
}
