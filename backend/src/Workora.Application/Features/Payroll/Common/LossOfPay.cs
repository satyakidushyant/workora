using Workora.Application.Features.Leave.Common;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Loss-of-pay days (FR-22.5, FR-28.2): the working days of approved unpaid leave, and days marked absent (a half day
/// counts 0.5) that no approved leave covers, within the days employed in the month. Holidays and weekly days off
/// are never loss of pay.
/// </summary>
public static class LossOfPay
{
    /// <summary>An approved leave: its dates, days and whether its type is paid.</summary>
    public sealed record Leave(DateOnly Start, DateOnly End, decimal DaysCount, bool Paid);

    /// <summary>A day of attendance and its status.</summary>
    public sealed record Mark(DateOnly Date, AttendanceStatus Status);

    /// <summary>
    /// The loss-of-pay days from <paramref name="from"/> to <paramref name="to"/>.
    /// </summary>
    public static decimal Days(DateOnly from, DateOnly to, IEnumerable<Leave> leaves, IEnumerable<Mark> marks,
        IReadOnlySet<DateOnly> holidays, WeeklyOff weeklyOff) =>
        Days(from, to, leaves, marks, holidays, weeklyOff.IsOff);

    /// <summary>
    /// The loss-of-pay days from <paramref name="from"/> to <paramref name="to"/>, with the employee's own days off
    /// (<paramref name="isDayOff"/>, for example a rotating roster's off days).
    /// </summary>
    public static decimal Days(DateOnly from, DateOnly to, IEnumerable<Leave> leaves, IEnumerable<Mark> marks,
        IReadOnlySet<DateOnly> holidays, Func<DateOnly, bool> isDayOff)
    {
        if (to < from)
        {
            return 0m;
        }

        var lop = 0m;
        var onLeave = new HashSet<DateOnly>();
        foreach (var leave in leaves)
        {
            var start = leave.Start > from ? leave.Start : from;
            var end = leave.End < to ? leave.End : to;
            if (end < start)
            {
                continue;
            }

            for (var day = start; day <= end; day = day.AddDays(1))
            {
                onLeave.Add(day);
            }

            if (!leave.Paid)
            {
                var halfDay = leave.Start == leave.End && leave.DaysCount == 0.5m;
                lop += LeaveDays.Count(start, end, halfDay, holidays, isDayOff);
            }
        }

        foreach (var mark in marks)
        {
            if (mark.Date < from || mark.Date > to || onLeave.Contains(mark.Date) || holidays.Contains(mark.Date) || isDayOff(mark.Date))
            {
                continue;
            }

            lop += mark.Status switch
            {
                AttendanceStatus.Absent => 1m,
                AttendanceStatus.HalfDay => 0.5m,
                _ => 0m,
            };
        }

        return lop;
    }
}
