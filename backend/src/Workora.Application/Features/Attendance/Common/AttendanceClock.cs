namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Turns "now" into the date and time on the wall clock of an employee's branch.
/// </summary>
public static class AttendanceClock
{
    /// <summary>
    /// Local date and time in <paramref name="timeZoneId"/> (IANA or Windows id). Unknown or empty ids mean UTC.
    /// </summary>
    public static (DateOnly Date, TimeOnly Time) Local(DateTimeOffset utcNow, string? timeZoneId)
    {
        var local = utcNow.ToUniversalTime();
        if (!string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            local = TimeZoneInfo.ConvertTime(local, zone);
        }

        return (DateOnly.FromDateTime(local.DateTime), TimeOnly.FromDateTime(local.DateTime));
    }

    /// <summary>
    /// True when a check-in at <paramref name="checkIn"/> is later than the shift start plus grace.
    /// Check-ins up to 12 hours before the start count as early, not late (this matters for night shifts).
    /// </summary>
    public static bool IsLate(TimeOnly checkIn, TimeOnly shiftStart, int graceMinutes)
    {
        // TimeOnly subtraction wraps around midnight, giving 0 to 24 hours.
        var minutesAfterStart = (int)Math.Floor((checkIn - shiftStart).TotalMinutes);
        return minutesAfterStart > graceMinutes && minutesAfterStart < 12 * 60;
    }
}
