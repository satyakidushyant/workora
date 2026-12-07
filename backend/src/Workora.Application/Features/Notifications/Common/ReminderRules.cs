using System.Globalization;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>Why an employee is reminded about a day.</summary>
public enum MissedPunch
{
    /// <summary>Checked in, never checked out.</summary>
    NoCheckOut = 1,

    /// <summary>Nothing recorded on a working day.</summary>
    NoRecord = 2
}

/// <summary>How close a document is to its expiry date.</summary>
public enum ExpiryStage
{
    /// <summary>Expires within 30 days.</summary>
    Month = 1,

    /// <summary>Expires within 7 days (today included).</summary>
    Week = 2,

    /// <summary>Expired in the last 30 days.</summary>
    Expired = 3
}

/// <summary>When and about what the daily reminders are sent (pure). Days are India days.</summary>
public static class ReminderRules
{
    /// <summary>India time.</summary>
    public static readonly TimeSpan India = TimeSpan.FromHours(5.5);

    /// <summary>Today in India.</summary>
    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(India).DateTime);

    /// <summary>Whether the day's reminders may go out yet (from <see cref="ReminderLimits.SendFromHour"/> India time).</summary>
    public static bool DueNow(DateTimeOffset now) => now.ToOffset(India).Hour >= ReminderLimits.SendFromHour;

    /// <summary>
    /// Why an employee is reminded about a day, or null. A check-in without a check-out always counts (an open correction aside); no record
    /// counts only on a working day of theirs, without leave, when the company recorded attendance for someone that day.
    /// </summary>
    public static MissedPunch? Missed(AttendanceRecord? record, bool onLeave, bool dayOff, bool openCorrection, bool companyRecordedAny)
    {
        if (openCorrection) return null;
        if (record != null) return record.CheckInTime.HasValue && !record.CheckOutTime.HasValue ? MissedPunch.NoCheckOut : null;
        return !onLeave && !dayOff && companyRecordedAny ? MissedPunch.NoRecord : null;
    }

    /// <summary>The key of a missed punch reminder or a day's summary: the day.</summary>
    public static string DayKey(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The stage of a document expiring on <paramref name="expiry"/>, or null when it is too far ahead or expired too long ago.</summary>
    public static ExpiryStage? Stage(DateOnly expiry, DateOnly today)
    {
        var days = expiry.DayNumber - today.DayNumber;
        if (days < -ReminderLimits.ExpiredWithinDays || days > ReminderLimits.MonthDays) return null;
        if (days < 0) return ExpiryStage.Expired;
        return days <= ReminderLimits.WeekDays ? ExpiryStage.Week : ExpiryStage.Month;
    }

    /// <summary>The key of a document reminder: its stage and expiry date, so a renewed date is reminded about again.</summary>
    public static string StageKey(ExpiryStage stage, DateOnly expiry) =>
        $"{stage.ToString().ToLowerInvariant()}:{expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// The keys of the stages a reminder at <paramref name="stage"/> stands for, itself and the later ones: once a later stage was
    /// reminded about, an earlier one is not (a document uploaded six days before expiry gets the week reminder only).
    /// </summary>
    public static IReadOnlyList<string> CoveringKeys(ExpiryStage stage, DateOnly expiry) =>
        Enum.GetValues<ExpiryStage>().Where(s => s >= stage).Select(s => StageKey(s, expiry)).ToList();
}
