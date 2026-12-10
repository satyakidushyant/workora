using Microsoft.Extensions.Logging;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Features.Emails.Common;

/// <summary>What a round of the sender did.</summary>
public sealed record EmailRunDto(int Sent, int Retrying, int Failed, int Purged);

/// <summary>Sends the outbox's due emails and deletes old ones; run by the background sender in system scope.</summary>
public interface IEmailDispatcher
{
    /// <summary>Sends up to <see cref="EmailLimits.BatchSize"/> due emails, each saved as soon as it is tried, then deletes old ones.</summary>
    Task<EmailRunDto> SendDueAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class EmailDispatcher : IEmailDispatcher
{
    private readonly IEmailOutboxRepository _outbox;
    private readonly IEmailTransport _transport;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<EmailDispatcher> _logger;
    private readonly ICompanyRepository _companies;
    private readonly ICompanyLogoStore _logos;

    /// <summary>Initializes a new instance.</summary>
    public EmailDispatcher(IEmailOutboxRepository outbox, IEmailTransport transport, IUnitOfWork unitOfWork, IDateTimeProvider clock,
        ILogger<EmailDispatcher> logger, ICompanyRepository companies, ICompanyLogoStore logos)
    {
        _companies = companies;
        _logos = logos;
        _outbox = outbox;
        _transport = transport;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<EmailRunDto> SendDueAsync(CancellationToken cancellationToken = default)
    {
        int sent = 0, retrying = 0, failed = 0;
        var logos = new Dictionary<int, CompanyLogo?>();
        foreach (var email in await _outbox.GetDueAsync(_clock.UtcNow, EmailLimits.BatchSize, cancellationToken))
        {
            try
            {
                var html = email.HtmlBody;
                EmailInlineImage? image = null;
                if (html.Contains(EmailTemplateCatalog.LogoTag, StringComparison.Ordinal))
                {
                    var logo = email.CompanyId is int companyId ? await LogoAsync(companyId, logos, cancellationToken) : null;
                    if (logo == null) html = html.Replace(EmailTemplateCatalog.LogoTag, string.Empty, StringComparison.Ordinal);
                    else image = new EmailInlineImage(logo.Bytes, logo.ContentType, CompanyLimits.LogoContentId);
                }

                await _transport.SendAsync(new EmailEnvelope(email.ToAddress, email.ToName, email.FromName, email.ReplyTo, email.Subject,
                    html, email.TextBody, email.Kind.ToString(), image), cancellationToken);
                email.MarkSent(_clock.UtcNow);
                sent++;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                email.MarkAttemptFailed(e.Message, _clock.UtcNow);
                _logger.LogWarning(EmailLogMessages.AttemptFailed, email.Id, email.ToAddress, email.Attempts, e.Message);
                if (email.Status == EmailStatus.Failed) failed++;
                else retrying++;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var purged = await _outbox.PurgeAsync(_clock.UtcNow.AddDays(-EmailLimits.KeepDays), cancellationToken);
        var run = new EmailRunDto(sent, retrying, failed, purged);
        if (sent + retrying + failed + purged > 0) _logger.LogInformation(EmailLogMessages.RoundDone, sent, retrying, failed, purged);
        return run;
    }

    /// <summary>The company's current logo, read once per round.</summary>
    private async Task<CompanyLogo?> LogoAsync(int companyId, Dictionary<int, CompanyLogo?> cache, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(companyId, out var cached)) return cached;
        var company = await _companies.GetByIdAsync(companyId, cancellationToken);
        var logo = await _logos.LoadAsync(company?.LogoFileKey, cancellationToken);
        cache[companyId] = logo;
        return logo;
    }
}
