using System.Globalization;
using Workora.Domain.Enums;

namespace Workora.Application.Features.SalaryRevisions.Common;

/// <summary>The arithmetic of salary revisions.</summary>
public static class SalaryRevisionRules
{
    /// <summary>The new monthly basic: a percentage is rounded to whole rupees, an amount is added as it is.</summary>
    public static decimal NewSalary(decimal current, SalaryRevisionKind kind, decimal value) => kind == SalaryRevisionKind.Percentage
        ? Math.Round(current * (1m + value / 100m), 0, MidpointRounding.AwayFromZero)
        : current + value;

    /// <summary>The change as a percentage of the current salary, to two places.</summary>
    public static decimal ChangePercent(decimal current, decimal next) =>
        current == 0m ? 0m : Math.Round((next - current) * 100m / current, 2, MidpointRounding.AwayFromZero);

    /// <summary>The first day a revision may apply from when <paramref name="lastPaidPeriod"/> (year × 12 + month − 1) is paid.</summary>
    public static DateOnly FirstOpenDay(int? lastPaidPeriod) => lastPaidPeriod is int p
        ? new DateOnly(p / 12, p % 12 + 1, 1).AddMonths(1)
        : DateOnly.MinValue;

    /// <summary>A paid month as words, e.g. March 2026.</summary>
    public static string MonthName(int period) => new DateOnly(period / 12, period % 12 + 1, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>A date as words, e.g. 1 Apr 2026.</summary>
    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
