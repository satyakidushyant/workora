using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Emails.Common;

/// <summary>An email to write: what it is, to whom, for which company and the values of its placeholders.</summary>
public sealed record EmailDraft(EmailKind Kind, string To, string? ToName, int? CompanyId, IReadOnlyDictionary<string, string> Values);

/// <summary>Who a company's emails come from: the sender name and where replies go.</summary>
public sealed record EmailSender(string FromName, string? ReplyTo);

/// <summary>A filled email.</summary>
public sealed record RenderedEmail(string Subject, string Html, string Text, EmailSender Sender);

/// <summary>Writes emails into the outbox in the company's name and wording; the caller saves.</summary>
public interface IEmailOutbox
{
    /// <summary>The company's sender name and reply-to (its own settings, else its name and contact email); Workora for none.</summary>
    Task<EmailSender> SenderAsync(int? companyId, CancellationToken cancellationToken = default);

    /// <summary>Fills a kind of email, in the given wording or else the company's (or Workora's).</summary>
    Task<RenderedEmail> RenderAsync(int? companyId, EmailKind kind, IReadOnlyDictionary<string, string> values, string? subject = null,
        string? body = null, CancellationToken cancellationToken = default);

    /// <summary>Adds the email to the outbox, to be sent by the background sender once saved.</summary>
    Task<OutboundEmail> QueueAsync(EmailDraft draft, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class EmailOutbox : IEmailOutbox
{
    private readonly IEmailOutboxRepository _outbox;
    private readonly IEmailTemplateRepository _templates;
    private readonly ISystemSettingRepository _settings;
    private readonly ICompanyRepository _companies;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance.</summary>
    public EmailOutbox(IEmailOutboxRepository outbox, IEmailTemplateRepository templates, ISystemSettingRepository settings,
        ICompanyRepository companies, IDateTimeProvider clock)
    {
        _outbox = outbox;
        _templates = templates;
        _settings = settings;
        _companies = companies;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<EmailSender> SenderAsync(int? companyId, CancellationToken cancellationToken = default)
    {
        if (companyId is not int id) return new EmailSender(EmailLimits.PlatformFromName, null);
        var company = await _companies.GetByIdAsync(id, cancellationToken);
        var fromName = (await _settings.GetByKeyAsync(id, EmailLimits.FromNameKey, cancellationToken))?.Value;
        var replyTo = (await _settings.GetByKeyAsync(id, EmailLimits.ReplyToKey, cancellationToken))?.Value;
        return new EmailSender(
            !string.IsNullOrWhiteSpace(fromName) ? fromName.Trim() : company?.Name ?? EmailLimits.PlatformFromName,
            !string.IsNullOrWhiteSpace(replyTo) ? replyTo.Trim() : string.IsNullOrWhiteSpace(company?.Email) ? null : company!.Email!.Trim());
    }

    /// <inheritdoc />
    public async Task<RenderedEmail> RenderAsync(int? companyId, EmailKind kind, IReadOnlyDictionary<string, string> values, string? subject = null,
        string? body = null, CancellationToken cancellationToken = default)
    {
        var definition = EmailTemplateCatalog.Get(kind);
        if (subject == null || body == null)
        {
            var own = definition.Editable && companyId.HasValue ? await _templates.GetAsync(companyId.Value, kind, cancellationToken) : null;
            subject ??= own?.Subject ?? definition.Subject;
            body ??= own?.Body ?? definition.Body;
        }

        var sender = await SenderAsync(companyId, cancellationToken);
        var company = companyId.HasValue ? await _companies.GetByIdAsync(companyId.Value, cancellationToken) : null;
        var filled = new Dictionary<string, string>(values, StringComparer.Ordinal);
        if (!filled.ContainsKey("company"))
        {
            filled["company"] = company?.Name ?? sender.FromName;
        }

        var (text, html) = EmailTemplateCatalog.Body(body, filled, sender.FromName, withLogo: company?.LogoFileKey != null);
        return new RenderedEmail(EmailTemplateCatalog.Subject(subject, filled), html, text, sender);
    }

    /// <inheritdoc />
    public async Task<OutboundEmail> QueueAsync(EmailDraft draft, CancellationToken cancellationToken = default)
    {
        var rendered = await RenderAsync(draft.CompanyId, draft.Kind, draft.Values, cancellationToken: cancellationToken);
        var email = OutboundEmail.Queue(draft.CompanyId, draft.Kind, draft.To, draft.ToName, rendered.Sender.FromName, rendered.Sender.ReplyTo,
            rendered.Subject, rendered.Html, rendered.Text, _clock.UtcNow);
        await _outbox.AddAsync(email, cancellationToken);
        return email;
    }
}

/// <summary>Workora's emails through the outbox; each saves at once.</summary>
public sealed class QueuedEmailService : IEmailService
{
    private readonly IEmailOutbox _outbox;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance.</summary>
    public QueuedEmailService(IEmailOutbox outbox, IUnitOfWork unitOfWork)
    {
        _outbox = outbox;
        _unitOfWork = unitOfWork;
    }

    private async Task QueueAsync(EmailDraft draft, CancellationToken cancellationToken)
    {
        await _outbox.QueueAsync(draft, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken cancellationToken = default) =>
        QueueAsync(new EmailDraft(EmailKind.PasswordReset, toEmail, null, null, new Dictionary<string, string> { ["link"] = resetLink }), cancellationToken);

    /// <inheritdoc />
    public Task SendWelcomeEmailAsync(string toEmail, string name, CancellationToken cancellationToken = default) =>
        QueueAsync(new EmailDraft(EmailKind.Welcome, toEmail, name, null, new Dictionary<string, string> { ["name"] = name }), cancellationToken);

    /// <inheritdoc />
    public Task SendOfferLetterEmailAsync(int companyId, string toEmail, string candidateName, string link, DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default) =>
        QueueAsync(new EmailDraft(EmailKind.OfferLetter, toEmail, candidateName, companyId, new Dictionary<string, string>
        {
            ["candidateName"] = candidateName,
            ["link"] = link,
            ["expiresOn"] = expiresAt.ToOffset(TimeSpan.FromHours(5.5)).ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
        }), cancellationToken);
}
