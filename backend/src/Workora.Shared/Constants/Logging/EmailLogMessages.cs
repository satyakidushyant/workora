namespace Workora.Shared.Constants.Logging;

/// <summary>Log messages of the email outbox and its sender. Bodies and links are never logged.</summary>
public static class EmailLogMessages
{
    /// <summary>An email left by the log transport.</summary>
    public const string Logged = "Email not delivered (Email:Delivery is Log): {Kind} to {To}, subject \"{Subject}\".";

    /// <summary>A round of the sender.</summary>
    public const string RoundDone = "Emails: {Sent} sent, {Retrying} to try again, {Failed} given up, {Purged} old ones deleted.";

    /// <summary>A failed try.</summary>
    public const string AttemptFailed = "Email {Id} to {To} could not be sent (try {Attempt}): {Error}";

    /// <summary>The sender failed.</summary>
    public const string RunFailed = "The email sender failed.";

    /// <summary>Notification emails were skipped.</summary>
    public const string NotificationEmailsSkipped = "Emails for the notification \"{Title}\" could not be queued and were skipped.";
}
