using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Domain.Entities;

/// <summary>A text message waiting to be sent, or sent (FR-37.2). Its text is dropped once it is sent.</summary>
public class OutboundSms : TenantOptionalEntity
{
    /// <summary>The company the text is from.</summary>
    public int CompanyId { get; private set; }

    /// <summary>What the text is for.</summary>
    public SmsKind Kind { get; private set; }

    /// <summary>The mobile number in international form (+ and digits).</summary>
    public string ToNumber { get; private set; } = null!;

    /// <summary>The recipient's name.</summary>
    public string? ToName { get; private set; }

    /// <summary>A short label for the log: the notification's title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>The text; empty once sent.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Where the text is.</summary>
    public SmsStatus Status { get; private set; }

    /// <summary>Attempts made.</summary>
    public int Attempts { get; private set; }

    /// <summary>When the text was queued.</summary>
    public DateTimeOffset QueuedAt { get; private set; }

    /// <summary>When the sender tries next.</summary>
    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>When the text was handed over.</summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>Why the last attempt failed.</summary>
    public string? LastError { get; private set; }

    private OutboundSms() { }

    /// <summary>Queues a text; the number must already be in international form.</summary>
    public static OutboundSms Queue(int companyId, SmsKind kind, string toNumber, string? toName, string title, string body, DateTimeOffset at) => new()
    {
        CompanyId = companyId,
        Kind = kind,
        ToNumber = toNumber.Trim(),
        ToName = string.IsNullOrWhiteSpace(toName) ? null : Cut(toName.Trim(), SmsLimits.NameMaxLength),
        Title = Cut(title.Trim(), SmsLimits.TitleMaxLength),
        Body = Cut(body, SmsLimits.BodyMaxLength),
        Status = SmsStatus.Pending,
        QueuedAt = at,
        NextAttemptAt = at,
        IsActive = true
    };

    /// <summary>Whether the text still waits to be sent.</summary>
    public bool IsPending => Status == SmsStatus.Pending;

    /// <summary>Whether a failed text can be sent again (its text is still kept).</summary>
    public bool CanRetry => Status == SmsStatus.Failed && Body.Length > 0;

    /// <summary>The text was handed over; its words are dropped.</summary>
    public void MarkSent(DateTimeOffset at)
    {
        Attempts++;
        Status = SmsStatus.Sent;
        SentAt = at;
        LastError = null;
        Body = string.Empty;
    }

    /// <summary>An attempt failed: try again later, or give up after the last attempt.</summary>
    public void MarkAttemptFailed(string error, DateTimeOffset at)
    {
        Attempts++;
        LastError = Cut(string.IsNullOrWhiteSpace(error) ? "Unknown error." : error.Trim(), SmsLimits.ErrorMaxLength);
        if (Attempts >= SmsLimits.MaxAttempts)
        {
            Status = SmsStatus.Failed;
            return;
        }

        NextAttemptAt = at.AddMinutes(SmsLimits.RetryMinutes[Math.Min(Attempts, SmsLimits.RetryMinutes.Length) - 1]);
    }

    /// <summary>Sends a failed text again from the start; false when it cannot be.</summary>
    public bool Retry(DateTimeOffset at)
    {
        if (!CanRetry) return false;
        Status = SmsStatus.Pending;
        Attempts = 0;
        NextAttemptAt = at;
        return true;
    }

    private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];
}
