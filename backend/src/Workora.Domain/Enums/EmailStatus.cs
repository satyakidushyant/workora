namespace Workora.Domain.Enums;

/// <summary>Where an email is in the outbox (<c>outbound_emails.status</c>).</summary>
public enum EmailStatus
{
    /// <summary>Waiting to be sent, or to be tried again.</summary>
    Pending = 1,

    /// <summary>Handed to the mail server.</summary>
    Sent = 2,

    /// <summary>Every try failed; it can be tried again by hand.</summary>
    Failed = 3
}
