using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Domain.Entities;

/// <summary>
/// An email in the outbox (FR-37.2). It is written with the change that causes it and sent by the background sender, which tries again
/// after 1, 5, 15 and 60 minutes before giving up. Once sent the bodies are cleared, as they may hold sign-in or offer links.
/// Platform emails (a password reset outside any organization) have no tenant or company.
/// </summary>
public class OutboundEmail : TenantOptionalEntity
{
    /// <summary>Gets the company the email is sent for, if any.</summary>
    public int? CompanyId { get; private set; }

    /// <summary>Gets what the email is.</summary>
    public EmailKind Kind { get; private set; }

    /// <summary>Gets the recipient's address.</summary>
    public string ToAddress { get; private set; } = null!;

    /// <summary>Gets the recipient's name, if known.</summary>
    public string? ToName { get; private set; }

    /// <summary>Gets the sender name shown to the recipient.</summary>
    public string FromName { get; private set; } = null!;

    /// <summary>Gets where replies go, if anywhere.</summary>
    public string? ReplyTo { get; private set; }

    /// <summary>Gets the subject.</summary>
    public string Subject { get; private set; } = null!;

    /// <summary>Gets the HTML body; empty once sent.</summary>
    public string HtmlBody { get; private set; } = string.Empty;

    /// <summary>Gets the plain-text body; empty once sent.</summary>
    public string TextBody { get; private set; } = string.Empty;

    /// <summary>Gets where the email is in the outbox.</summary>
    public EmailStatus Status { get; private set; }

    /// <summary>Gets how many times sending was tried.</summary>
    public int Attempts { get; private set; }

    /// <summary>Gets when it was queued.</summary>
    public DateTimeOffset QueuedAt { get; private set; }

    /// <summary>Gets when it is next tried.</summary>
    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>Gets when it was sent.</summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>Gets why the last try failed.</summary>
    public string? LastError { get; private set; }

    private OutboundEmail() { }

    /// <summary>Puts an email in the outbox, to be sent at once.</summary>
    public static OutboundEmail Queue(int? companyId, EmailKind kind, string toAddress, string? toName, string fromName, string? replyTo,
        string subject, string htmlBody, string textBody, DateTimeOffset at) => new()
    {
        CompanyId = companyId,
        Kind = kind,
        ToAddress = toAddress.Trim(),
        ToName = string.IsNullOrWhiteSpace(toName) ? null : Cut(toName.Trim(), EmailLimits.NameMaxLength),
        FromName = Cut(fromName.Trim(), EmailLimits.NameMaxLength),
        ReplyTo = string.IsNullOrWhiteSpace(replyTo) ? null : replyTo.Trim(),
        Subject = Cut(subject, EmailLimits.SubjectMaxLength),
        HtmlBody = htmlBody,
        TextBody = textBody,
        Status = EmailStatus.Pending,
        QueuedAt = at,
        NextAttemptAt = at,
        IsActive = true
    };

    /// <summary>Whether it waits to be sent.</summary>
    public bool IsPending => Status == EmailStatus.Pending;

    /// <summary>Records that the mail server took it, and clears the bodies.</summary>
    public void MarkSent(DateTimeOffset at)
    {
        Attempts++;
        Status = EmailStatus.Sent;
        SentAt = at;
        LastError = null;
        HtmlBody = string.Empty;
        TextBody = string.Empty;
    }

    /// <summary>Records a failed try: it is tried again later, or given up after <see cref="EmailLimits.MaxAttempts"/> tries.</summary>
    public void MarkAttemptFailed(string error, DateTimeOffset at)
    {
        Attempts++;
        LastError = Cut(string.IsNullOrWhiteSpace(error) ? "Unknown error." : error.Trim(), EmailLimits.ErrorMaxLength);
        if (Attempts >= EmailLimits.MaxAttempts)
        {
            Status = EmailStatus.Failed;
            return;
        }

        NextAttemptAt = at.AddMinutes(EmailLimits.RetryMinutes[Math.Min(Attempts, EmailLimits.RetryMinutes.Length) - 1]);
    }

    /// <summary>Sends a failed email again from the start. Only a failed email whose bodies are kept can be.</summary>
    public bool Retry(DateTimeOffset at)
    {
        if (Status != EmailStatus.Failed || HtmlBody.Length == 0) return false;
        Status = EmailStatus.Pending;
        Attempts = 0;
        NextAttemptAt = at;
        return true;
    }

    private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];
}
