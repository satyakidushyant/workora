using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FinancialYears.Common;

/// <summary>What the caller may do with a financial year.</summary>
public sealed record FinancialYearActions(bool CanEdit, bool CanMakeCurrent, bool CanClose, bool CanReopen, bool CanDelete);

/// <summary>Rules of financial years (pure).</summary>
public static class FinancialYearRules
{
    /// <summary>The usual name: FY 2026-27, or FY 2026 for a year inside one calendar year.</summary>
    public static string DefaultName(DateOnly start, DateOnly end) =>
        start.Year == end.Year ? $"FY {start.Year}" : $"FY {start.Year}-{end.Year % 100:D2}";

    /// <summary>Whole months from the start month to the end month.</summary>
    public static int Months(DateOnly start, DateOnly end) => (end.Year * 12 + end.Month) - (start.Year * 12 + start.Month) + 1;

    /// <summary>The problem with the dates, or null: whole months, at most 15.</summary>
    public static string? CheckDates(DateOnly start, DateOnly end)
    {
        if (start.Day != 1) return FinancialYearMessages.StartFirstOfMonth;
        if (end <= start) return FinancialYearMessages.EndAfterStart;
        if (end.Day != DateTime.DaysInMonth(end.Year, end.Month)) return FinancialYearMessages.EndLastOfMonth;
        return Months(start, end) > FinancialYearLimits.MaxMonths ? FinancialYearMessages.TooLong : null;
    }

    /// <summary>Another year of the company sharing a day with these dates.</summary>
    public static FinancialYear? Overlap(IEnumerable<FinancialYear> years, DateOnly start, DateOnly end, int? excludeId) =>
        years.FirstOrDefault(y => y.Id != excludeId && y.StartDate <= end && start <= y.EndDate);

    /// <summary>Another year with the same name (case ignored).</summary>
    public static FinancialYear? SameName(IEnumerable<FinancialYear> years, string name, int? excludeId) =>
        years.FirstOrDefault(y => y.Id != excludeId && string.Equals(y.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>The year right after this one (starting the day after it ends), if any.</summary>
    public static FinancialYear? Next(IEnumerable<FinancialYear> years, FinancialYear year) =>
        years.FirstOrDefault(y => y.Id != year.Id && y.StartDate == year.EndDate.AddDays(1));

    /// <summary>Closed, Current, Ended (over but not closed), Upcoming or Open.</summary>
    public static string Status(FinancialYear y, DateOnly today) =>
        y.IsClosed ? FinancialYearLimits.Closed
        : y.IsCurrent ? FinancialYearLimits.Current
        : y.EndDate < today ? FinancialYearLimits.Ended
        : y.StartDate > today ? FinancialYearLimits.Upcoming
        : FinancialYearLimits.Open;

    /// <summary>Whether the payroll month falls in the year.</summary>
    public static bool Contains(FinancialYear year, int periodYear, int periodMonth)
    {
        var first = new DateOnly(periodYear, periodMonth, 1);
        return year.StartDate <= first && year.EndDate >= first;
    }

    /// <summary>Why the year cannot be closed, or null.</summary>
    public static string? CloseProblem(IReadOnlyCollection<FinancialYear> years, FinancialYear year, DateOnly today)
    {
        if (year.IsClosed) return FinancialYearMessages.AlreadyClosed;
        if (year.EndDate >= today) return FinancialYearMessages.NotEnded;
        var earlierOpen = years.Where(y => y.StartDate < year.StartDate && !y.IsClosed).OrderBy(y => y.StartDate).FirstOrDefault();
        if (earlierOpen != null) return string.Format(FinancialYearMessages.EarlierOpenFormat, earlierOpen.Name);
        if (year.IsCurrent && Next(years, year) is not { IsClosed: false }) return FinancialYearMessages.NextNeeded;
        return null;
    }

    /// <summary>Why the year cannot be reopened, or null.</summary>
    public static string? ReopenProblem(IReadOnlyCollection<FinancialYear> years, FinancialYear year)
    {
        if (!year.IsClosed) return FinancialYearMessages.NotClosed;
        var laterClosed = years.Where(y => y.StartDate > year.StartDate && y.IsClosed).OrderByDescending(y => y.StartDate).FirstOrDefault();
        return laterClosed == null ? null : string.Format(FinancialYearMessages.LaterClosedFormat, laterClosed.Name);
    }

    /// <summary>Why the year cannot be removed, or null.</summary>
    public static string? DeleteProblem(FinancialYear year) =>
        year.IsClosed ? FinancialYearMessages.ClosedCannotBeDeleted : year.IsCurrent ? FinancialYearMessages.CurrentCannotBeDeleted : null;

    /// <summary>What the caller may do.</summary>
    public static FinancialYearActions Actions(IReadOnlyCollection<FinancialYear> years, FinancialYear y, DateOnly today, bool canManage) =>
        !canManage ? new(false, false, false, false, false)
        : new(!y.IsClosed, !y.IsClosed && !y.IsCurrent, CloseProblem(years, y, today) == null, ReopenProblem(years, y) == null, DeleteProblem(y) == null);

    /// <summary>The year to suggest adding: 12 months after the latest year, or the year containing today.</summary>
    public static (DateOnly Start, DateOnly End) Suggested(IEnumerable<FinancialYear> years, int startMonth, DateOnly today)
    {
        var last = years.OrderByDescending(y => y.EndDate).FirstOrDefault();
        DateOnly start;
        if (last == null)
        {
            startMonth = startMonth is >= 1 and <= 12 ? startMonth : 4;
            start = new DateOnly(today.Month >= startMonth ? today.Year : today.Year - 1, startMonth, 1);
        }
        else
        {
            start = last.EndDate.AddDays(1);
        }
        return (start, start.AddMonths(FinancialYearLimits.UsualMonths).AddDays(-1));
    }

    /// <summary>Today in India.</summary>
    public static DateOnly Today(DateTimeOffset utcNow) => DateOnly.FromDateTime(utcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
}
