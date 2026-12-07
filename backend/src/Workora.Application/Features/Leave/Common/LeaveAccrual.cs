using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Leave accrual and carry-forward rules (FR-21.1, FR-21.3): a yearly type credits its whole quota for the year, a
/// monthly type a twelfth of it at the start of each month; unused days up to the type's limit carry into the next year.
/// </summary>
public static class LeaveAccrual
{
    /// <summary>
    /// Months of <paramref name="year"/> credited on <paramref name="today"/>: all of a past year, none of a future one.
    /// </summary>
    public static int MonthsCredited(int year, DateOnly today, LeaveYear? leaveYear = null) =>
        (leaveYear ?? LeaveYear.Calendar).MonthsCredited(year, today);

    /// <summary>
    /// The days credited for the first <paramref name="months"/> months of a year.
    /// </summary>
    public static decimal Entitlement(LeaveType type, int months) =>
        type.AccrualMethod == LeaveAccrualMethod.Monthly
            ? Math.Round(type.AnnualQuota * Math.Clamp(months, 0, 12) / 12m, 2, MidpointRounding.AwayFromZero)
            : type.AnnualQuota;

    /// <summary>
    /// The days credited for <paramref name="year"/> as of <paramref name="today"/>.
    /// </summary>
    public static decimal Opening(LeaveType type, int year, DateOnly today, LeaveYear? leaveYear = null) =>
        Entitlement(type, MonthsCredited(year, today, leaveYear));

    /// <summary>
    /// A new balance holding what has been credited so far.
    /// </summary>
    public static LeaveBalance NewBalance(int employeeId, LeaveType type, int year, DateOnly today, LeaveYear? leaveYear = null)
    {
        var months = MonthsCredited(year, today, leaveYear);
        return LeaveBalance.Create(employeeId, type.Id, year, Entitlement(type, months),
            accruedThroughMonth: type.AccrualMethod == LeaveAccrualMethod.Monthly ? months : 12);
    }

    /// <summary>
    /// Credits a monthly balance for the months that have started since it was last credited; returns the days added.
    /// </summary>
    public static decimal TopUp(LeaveBalance balance, LeaveType type, DateOnly today, LeaveYear? leaveYear = null)
    {
        if (type.AccrualMethod != LeaveAccrualMethod.Monthly)
        {
            return 0m;
        }

        var months = MonthsCredited(balance.Year, today, leaveYear);
        if (months <= balance.AccruedThroughMonth)
        {
            return 0m;
        }

        var days = Entitlement(type, months) - Entitlement(type, balance.AccruedThroughMonth);
        balance.Accrue(days, months);
        return days;
    }

    /// <summary>
    /// Days carried into the next year: the unused days of <paramref name="previous"/> (or the whole year's quota when
    /// the employee had no balance), up to the type's limit.
    /// </summary>
    public static decimal CarryForward(LeaveType type, LeaveBalance? previous)
    {
        if (type.CarryForwardLimit <= 0)
        {
            return 0m;
        }

        var unused = previous?.AvailableDays ?? Entitlement(type, 12);
        return Math.Min(type.CarryForwardLimit, Math.Max(0m, unused));
    }
}
