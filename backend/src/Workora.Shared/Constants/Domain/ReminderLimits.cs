namespace Workora.Shared.Constants.Domain;

/// <summary>Limits and timing of the daily reminders (missed punches and expiring documents).</summary>
public static class ReminderLimits
{
    /// <summary>Longest <c>sent_reminders.key</c>.</summary>
    public const int KeyMaxLength = 40;

    /// <summary>The hour of the day (India time) from which the day's reminders are sent.</summary>
    public const int SendFromHour = 9;

    /// <summary>A document is first reminded about this many days before it expires.</summary>
    public const int MonthDays = 30;

    /// <summary>And again this many days before.</summary>
    public const int WeekDays = 7;

    /// <summary>An expired document is reminded about once, if it expired at most this many days ago.</summary>
    public const int ExpiredWithinDays = 30;
}
