using System.Globalization;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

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

    /// <summary>A month already paid at the old salary, with the days paid.</summary>
    public sealed record PaidMonth(int Year, int Month, decimal PaidDays);

    /// <summary>A paid month's salary earnings at the old and the revised salary.</summary>
    public sealed record MonthArrear(int Year, int Month, decimal PaidDays, decimal PaidGross, decimal RevisedGross)
    {
        /// <summary>What is owed for the month.</summary>
        public decimal Amount => RevisedGross - PaidGross;
    }

    /// <summary>The earliest day a raise may start from: the first of the month <see cref="SalaryRevisionLimits.MaxArrearMonths"/> months back.</summary>
    public static DateOnly EarliestArrearsDay(DateOnly today) => new DateOnly(today.Year, today.Month, 1).AddMonths(-SalaryRevisionLimits.MaxArrearMonths);

    /// <summary>A salary structure's lines as payroll works them out.</summary>
    public static IReadOnlyList<PayrollCalculator.ComponentInput> Components(SalaryStructure? structure) =>
        structure?.Components?.Select(c => new PayrollCalculator.ComponentInput(c.Name, c.Code, c.Type, c.CalculationType, c.DefaultValue, c.Formula, c.IsPfWage, c.IsEsiWage)).ToList()
        ?? new List<PayrollCalculator.ComponentInput>();

    /// <summary>
    /// For each paid month, the salary earnings (basic and the structure's earnings, for the days paid) at the old and the
    /// revised salary; months where the revision adds nothing are left out. Payroll pays a whole month at the salary in
    /// force on its last day, so a month is owed in full however late in it the revision starts.
    /// </summary>
    public static IReadOnlyList<MonthArrear> Arrears(IEnumerable<PaidMonth> months, decimal oldBasic, IReadOnlyList<PayrollCalculator.ComponentInput> oldComponents,
        decimal newBasic, IReadOnlyList<PayrollCalculator.ComponentInput> newComponents) =>
        months.GroupBy(m => (m.Year, m.Month)).Select(g => g.First())
            .OrderBy(m => m.Year).ThenBy(m => m.Month)
            .Select(m =>
            {
                var days = DateTime.DaysInMonth(m.Year, m.Month);
                var paid = PayrollCalculator.Calculate(oldBasic, oldComponents, m.PaidDays, days).Gross;
                var revised = PayrollCalculator.Calculate(newBasic, newComponents, m.PaidDays, days).Gross;
                return new MonthArrear(m.Year, m.Month, m.PaidDays, paid, revised);
            })
            .Where(a => a.Amount > 0)
            .ToList();

    /// <summary>"June 2026, July 2026" for the months of some arrears.</summary>
    public static string MonthsText(IEnumerable<(int Year, int Month)> months) =>
        string.Join(", ", months.OrderBy(m => m.Year).ThenBy(m => m.Month).Select(m => MonthName(m.Year * 12 + m.Month - 1)));
}
