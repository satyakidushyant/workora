using Workora.Domain.Entities;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Late and early-exit minutes of a day against its shift, on the branch's wall clock (FR-17.3). Late counts from the shift start once
/// the grace period is passed; early exit counts up to the shift end. Gaps of 12 hours or more are not counted.
/// </summary>
public static class ShiftTiming
{
    private const int MaxMinutes = 12 * 60;

    /// <summary>Late and early-exit minutes for a day's check-in and check-out.</summary>
    public static (int Late, int EarlyExit) For(DateOnly day, DateTimeOffset? checkIn, DateTimeOffset? checkOut, Shift? shift, string? timeZoneId)
    {
        if (shift == null)
        {
            return (0, 0);
        }

        var start = day.ToDateTime(shift.StartTime);
        var end = (shift.SpansMidnight ? day.AddDays(1) : day).ToDateTime(shift.EndTime);
        var late = 0;
        var early = 0;
        if (checkIn.HasValue)
        {
            var minutes = (int)Math.Floor((Wall(checkIn.Value, timeZoneId) - start).TotalMinutes);
            if (minutes > shift.GracePeriodMinutes && minutes < MaxMinutes) late = minutes;
        }

        if (checkOut.HasValue)
        {
            var minutes = (int)Math.Floor((end - Wall(checkOut.Value, timeZoneId)).TotalMinutes);
            if (minutes > 0 && minutes < MaxMinutes) early = minutes;
        }

        return (late, early);
    }

    private static DateTime Wall(DateTimeOffset moment, string? timeZoneId)
    {
        var utc = moment.ToUniversalTime();
        if (!string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return TimeZoneInfo.ConvertTime(utc, zone).DateTime;
        }

        return utc.DateTime;
    }
}
