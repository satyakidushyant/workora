namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Where a rotating roster stands on a date. The cycle day worked on the start date is <c>startDayIndex</c>; each later day moves one
/// day on, wrapping round after the last day of the cycle.
/// </summary>
public static class RosterCycle
{
    /// <summary>
    /// The cycle day (from 0) worked on <paramref name="date"/>: <c>(startDayIndex + days since startDate) mod cycleDays</c>.
    /// </summary>
    /// <remarks>A start day past the end of the cycle (a cycle shortened after the roster ended) wraps round too.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The date is before the start date, the cycle is empty or the start day is negative.</exception>
    public static int DayIndexOn(DateOnly startDate, int startDayIndex, int cycleDays, DateOnly date)
    {
        if (cycleDays < 1) throw new ArgumentOutOfRangeException(nameof(cycleDays));
        if (startDayIndex < 0) throw new ArgumentOutOfRangeException(nameof(startDayIndex));
        if (date < startDate) throw new ArgumentOutOfRangeException(nameof(date));

        return (int)((startDayIndex + (long)(date.DayNumber - startDate.DayNumber)) % cycleDays);
    }

    /// <summary>
    /// The shift worked on <paramref name="date"/>, or null on a day off.
    /// </summary>
    /// <param name="days">The shift of each cycle day, in order (null for a day off).</param>
    /// <param name="startDate">The first day on the roster.</param>
    /// <param name="startDayIndex">The cycle day worked on the start date, from 0.</param>
    /// <param name="date">The day asked about, on or after the start date.</param>
    public static int? ShiftOn(IReadOnlyList<int?> days, DateOnly startDate, int startDayIndex, DateOnly date) =>
        days[DayIndexOn(startDate, startDayIndex, days.Count, date)];

    /// <summary>
    /// The shift runs from <paramref name="from"/> to <paramref name="to"/>: consecutive days on the same shift are merged and days off
    /// are left out. Days before the start date are skipped.
    /// </summary>
    /// <param name="days">The shift of each cycle day, in order (null for a day off).</param>
    /// <param name="startDate">The first day on the roster.</param>
    /// <param name="startDayIndex">The cycle day worked on the start date, from 0.</param>
    /// <param name="from">The first day to cover.</param>
    /// <param name="to">The last day to cover.</param>
    public static IReadOnlyList<RosterRun> Runs(IReadOnlyList<int?> days, DateOnly startDate, int startDayIndex, DateOnly from, DateOnly to)
    {
        var runs = new List<RosterRun>();
        if (from < startDate) from = startDate;
        if (to < from) return runs;

        int? shift = null;
        var runStart = from;
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var today = ShiftOn(days, startDate, startDayIndex, day);
            if (today == shift) continue;

            if (shift is int open) runs.Add(new RosterRun(open, runStart, day.AddDays(-1)));
            shift = today;
            runStart = day;
        }

        if (shift is int last) runs.Add(new RosterRun(last, runStart, to));
        return runs;
    }
}
