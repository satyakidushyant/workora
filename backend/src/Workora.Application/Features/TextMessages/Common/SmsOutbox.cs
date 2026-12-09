using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.TextMessages.Common;

/// <summary>Queues text messages from a company; the background sender sends them (FR-37.2).</summary>
public interface ISmsOutbox
{
    /// <summary>Queues a text to a number already in international form, in the company's organization; the caller saves.</summary>
    Task<OutboundSms> QueueAsync(int companyId, SmsKind kind, string number, string? name, string title, string body,
        CancellationToken cancellationToken = default);

    /// <summary>The company's name, which starts each text.</summary>
    Task<string> CompanyNameAsync(int companyId, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class SmsOutbox : ISmsOutbox
{
    private readonly ISmsOutboxRepository _outbox;
    private readonly ICompanyRepository _companies;
    private readonly IDateTimeProvider _clock;

    public SmsOutbox(ISmsOutboxRepository outbox, ICompanyRepository companies, IDateTimeProvider clock)
    {
        _outbox = outbox;
        _companies = companies;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<OutboundSms> QueueAsync(int companyId, SmsKind kind, string number, string? name, string title, string body,
        CancellationToken cancellationToken = default)
    {
        var sms = OutboundSms.Queue(companyId, kind, number, name, title, body, _clock.UtcNow);
        // Stamped here too, so texts queued by background jobs (system scope) still show in the company's log.
        if (await _companies.GetByIdAsync(companyId, cancellationToken) is { } company) sms.AssignTenant(company.TenantId);
        await _outbox.AddAsync(sms, cancellationToken);
        return sms;
    }

    /// <inheritdoc />
    public async Task<string> CompanyNameAsync(int companyId, CancellationToken cancellationToken = default) =>
        (await _companies.GetByIdAsync(companyId, cancellationToken))?.Name ?? "Workora";
}
