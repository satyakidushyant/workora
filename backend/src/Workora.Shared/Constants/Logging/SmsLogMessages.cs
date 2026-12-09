namespace Workora.Shared.Constants.Logging;

/// <summary>Log messages of text messages (FR-37.2).</summary>
public static class SmsLogMessages
{
    /// <summary>Sms:Delivery is Log: the text was only written to the log.</summary>
    public const string Logged = "Text not delivered (Sms:Delivery is Log): {Kind} to {To}.";

    /// <summary>A round of the sender.</summary>
    public const string RoundDone = "Texts: {Sent} sent, {Retrying} to try again, {Failed} given up, {Purged} old ones deleted.";

    /// <summary>One attempt failed.</summary>
    public const string AttemptFailed = "Text {Id} to {To} could not be sent (try {Attempt}): {Error}";

    /// <summary>The background sender's round failed.</summary>
    public const string RunFailed = "The text message sender failed this round.";

    /// <summary>Texts for a notification could not be queued.</summary>
    public const string NotificationTextsSkipped = "Texts for the notification \"{Title}\" could not be queued and were skipped.";
}
