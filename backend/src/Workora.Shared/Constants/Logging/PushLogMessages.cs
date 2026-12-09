namespace Workora.Shared.Constants.Logging;

/// <summary>Log messages of browser push notifications (FR-37.2).</summary>
public static class PushLogMessages
{
    /// <summary>A push service refused a message.</summary>
    public const string SendFailed = "Push to device {Id} at {Host} failed: {Error}";

    /// <summary>Devices whose push address no longer works were removed.</summary>
    public const string Removed = "Removed {Count} device(s) whose push address no longer works.";

    /// <summary>The background sender failed on a batch.</summary>
    public const string RunFailed = "The push sender failed on a batch.";

    /// <summary>The queue was full and messages were dropped.</summary>
    public const string Dropped = "The push queue is full; the oldest messages were dropped.";

    /// <summary>Push messages for a notification could not be queued.</summary>
    public const string NotificationPushSkipped = "Push messages for the notification \"{Title}\" could not be queued and were skipped.";
}
