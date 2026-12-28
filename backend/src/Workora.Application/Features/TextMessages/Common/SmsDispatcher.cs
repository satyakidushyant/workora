using Microsoft.Extensions.Logging;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Features.TextMessages.Common;

/// <summary>What one round of the text sender did.</summary>
public sealed record SmsRunDto(int Sent, int Retrying, int Failed, int Purged);

/// <summary>Sends due text messages and clears old ones from the log (FR-37.2).</summary>
public interface ISmsDispatcher
{
    /// <summary>Sends every due text, then deletes sent and failed ones past the keep period.</summary>
    Task<SmsRunDto> SendDueAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class SmsDispatcher : ISmsDispatcher
{
    private readonly ISmsOutboxRepository _outbox;
    private readonly ISmsTransport _transport;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<SmsDispatcher> _logger;

    public SmsDispatcher(ISmsOutboxRepository outbox, ISmsTransport transport, IUnitOfWork unitOfWork, IDateTimeProvider clock,
        ILogger<SmsDispatcher> logger)
    {
        _outbox = outbox;
        _transport = transport;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SmsRunDto> SendDueAsync(CancellationToken cancellationToken = default)
    {
        int sent = 0, retrying = 0, failed = 0;
        foreach (var sms in await _outbox.GetDueAsync(_clock.UtcNow, SmsLimits.BatchSize, cancellationToken))
        {
            try
            {
                await _transport.SendAsync(new SmsEnvelope(sms.ToNumber, sms.Body, sms.Kind.ToString(), $"sms-{sms.Uuid}"), cancellationToken);
                sms.MarkSent(_clock.UtcNow);
                sent++;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                sms.MarkAttemptFailed(e.Message, _clock.UtcNow);
                _logger.LogWarning(SmsLogMessages.AttemptFailed, sms.Id, SmsText.Masked(sms.ToNumber), sms.Attempts, e.Message);
                if (sms.Status == SmsStatus.Failed) failed++;
                else retrying++;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var purged = await _outbox.PurgeAsync(_clock.UtcNow.AddDays(-SmsLimits.KeepDays), cancellationToken);
        if (sent + retrying + failed + purged > 0) _logger.LogInformation(SmsLogMessages.RoundDone, sent, retrying, failed, purged);
        return new SmsRunDto(sent, retrying, failed, purged);
    }
}
