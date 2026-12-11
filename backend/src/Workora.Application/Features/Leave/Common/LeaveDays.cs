namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Works out how many leave days a date range uses.
/// </summary>
public static class LeaveDays
{
    /// <summary>
    /// Counts the working days from <paramref name="start"/> to <paramref name="end"/> (both included),
    /// skipping weekly days off and holidays. A half day counts as 0.5 and is only valid for a single working day.
    /// </summary>
    public static decimal Count(DateOnly start, DateOnly end, bool halfDay, IReadOnlySet<DateOnly> holidays, WeeklyOff weeklyOff) =>
        Count(start, end, halfDay, holidays, weeklyOff.IsOff);

    /// <summary>
    /// Counts the working days from <paramref name="start"/> to <paramref name="end"/> (both included), skipping the employee's days
    /// off (<paramref name="isDayOff"/>, for example a rotating roster's off days) and holidays. A half day counts as 0.5 and is only
    /// valid for a single working day.
    /// </summary>
    public static decimal Count(DateOnly start, DateOnly end, bool halfDay, IReadOnlySet<DateOnly> holidays, Func<DateOnly, bool> isDayOff)
    {
        if (end < start)
        {
            return 0;
        }

        var days = 0;
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (!holidays.Contains(day) && !isDayOff(day))
            {
                days++;
            }
        }

        if (halfDay)
        {
            return days == 1 ? 0.5m : 0;
        }

        return days;
    }
}
