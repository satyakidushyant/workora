using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Works out one employee's payslip for a month.
/// <list type="bullet">
/// <item>Basic and fixed earnings are paid for the days employed in the month (joining or leaving mid-month).</item>
/// <item>"% of basic" uses the prorated basic. "% of gross" earnings use the gross of basic and the other earnings.</item>
/// <item>Deductions are worked out on the final gross; fixed deductions are not prorated. Net pay is never below zero.</item>
/// </list>
/// </summary>
public static class PayrollCalculator
{
    /// <summary>The code used for the basic salary line. Structures cannot use it for a component.</summary>
    public const string BasicCode = "BASIC";

    /// <summary>One component of a salary structure.</summary>
    public sealed record ComponentInput(string Name, string Code, ComponentType Type, CalculationType CalculationType, decimal Value, string? Formula = null,
        bool IsPfWage = false, bool IsEsiWage = true, bool IsTaxable = true);

    /// <summary>One line of the payslip.</summary>
    public sealed record Line(string Name, string Code, ComponentType Type, decimal Amount);

    /// <summary>The worked-out payslip.</summary>
    public sealed record Result(decimal PaidDays, int DaysInMonth, decimal Gross, decimal Deductions, decimal Net, IReadOnlyList<Line> Lines,
        decimal PfWages = 0m, decimal EsiWages = 0m, decimal NonTaxable = 0m);

    /// <summary>
    /// Returns the days of the month the employee was employed (0 when not employed that month).
    /// </summary>
    public static (int PaidDays, int DaysInMonth) PaidDays(int year, int month, DateOnly hireDate, DateOnly? terminationDate)
    {
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var first = new DateOnly(year, month, 1);
        var last = new DateOnly(year, month, daysInMonth);
        var from = hireDate > first ? hireDate : first;
        var to = terminationDate.HasValue && terminationDate.Value < last ? terminationDate.Value : last;
        var paid = to < from ? 0 : to.DayNumber - from.DayNumber + 1;
        return (paid, daysInMonth);
    }

    /// <summary>
    /// Works out the payslip lines for a monthly basic of <paramref name="monthlyBasic"/>.
    /// </summary>
    public static Result Calculate(decimal monthlyBasic, IEnumerable<ComponentInput> components, decimal paidDays, int daysInMonth)
    {
        var list = components.ToList();
        var fraction = daysInMonth <= 0 ? 0m : Math.Clamp(paidDays / daysInMonth, 0m, 1m);
        var basic = Round(monthlyBasic * fraction);

        // What formulas may use: the basic, the days and each line once worked out (see PayFormula.StructureProblems).
        var values = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            [PayFormula.Basic] = basic,
            [PayFormula.MonthlyBasic] = monthlyBasic,
            [PayFormula.PaidDays] = paidDays,
            [PayFormula.MonthDays] = daysInMonth
        };
        decimal Formula(ComponentInput c) => Round(Math.Max(0m, PayFormula.Evaluate(c.Formula, values)));

        var earnings = new List<Line> { new("Basic", BasicCode, ComponentType.Earning, basic) };
        foreach (var c in list.Where(c => c.Type == ComponentType.Earning && c.CalculationType is CalculationType.Fixed or CalculationType.PercentageOfBasic))
        {
            var amount = c.CalculationType == CalculationType.Fixed ? Round(c.Value * fraction) : Round(basic * c.Value / 100m);
            earnings.Add(new Line(c.Name, c.Code, c.Type, amount));
            values[c.Code] = amount;
        }

        foreach (var c in list.Where(c => c.Type == ComponentType.Earning && c.CalculationType == CalculationType.Formula))
        {
            var amount = Formula(c);
            earnings.Add(new Line(c.Name, c.Code, c.Type, amount));
            values[c.Code] = amount;
        }

        var baseGross = earnings.Sum(l => l.Amount);
        foreach (var c in list.Where(c => c.Type == ComponentType.Earning && c.CalculationType == CalculationType.PercentageOfGross))
        {
            var amount = Round(baseGross * c.Value / 100m);
            earnings.Add(new Line(c.Name, c.Code, c.Type, amount));
            values[c.Code] = amount;
        }

        var gross = earnings.Sum(l => l.Amount);
        values[PayFormula.Gross] = gross;

        // Statutory wages: the basic and the earnings flagged for each (a code twice counts each line).
        var flagged = list.Where(c => c.Type == ComponentType.Earning).ToList();
        decimal Wages(Func<ComponentInput, bool> counts) => basic + earnings.Skip(1)
            .Zip(EarningOrder(flagged), (line, c) => counts(c) ? line.Amount : 0m).Sum();
        var pfWages = Wages(c => c.IsPfWage);
        var esiWages = Wages(c => c.IsEsiWage);
        var nonTaxable = earnings.Skip(1).Zip(EarningOrder(flagged), (line, c) => IncomeTax.IsLeftOut(c) ? line.Amount : 0m).Sum();
        values[PayFormula.PfWages] = pfWages;
        values[PayFormula.EsiWages] = esiWages;
        var deductions = new List<Line>();
        foreach (var c in list.Where(c => c.Type == ComponentType.Deduction && c.CalculationType != CalculationType.Formula))
        {
            var amount = c.CalculationType switch
            {
                CalculationType.Fixed => paidDays > 0 ? Round(c.Value) : 0m,
                CalculationType.PercentageOfBasic => Round(basic * c.Value / 100m),
                _ => Round(gross * c.Value / 100m)
            };
            deductions.Add(new Line(c.Name, c.Code, c.Type, amount));
            values[c.Code] = amount;
        }

        foreach (var c in list.Where(c => c.Type == ComponentType.Deduction && c.CalculationType == CalculationType.Formula))
        {
            var amount = Formula(c);
            deductions.Add(new Line(c.Name, c.Code, c.Type, amount));
            values[c.Code] = amount;
        }

        var totalDeductions = deductions.Sum(l => l.Amount);
        var net = Math.Max(0m, gross - totalDeductions);
        return new Result(paidDays, daysInMonth, gross, totalDeductions, net, earnings.Concat(deductions).ToList(), pfWages, esiWages, nonTaxable);
    }

    // The earnings in the order Calculate adds their lines after the basic.
    private static IEnumerable<ComponentInput> EarningOrder(IReadOnlyList<ComponentInput> earnings) =>
        earnings.Where(c => c.CalculationType is CalculationType.Fixed or CalculationType.PercentageOfBasic)
            .Concat(earnings.Where(c => c.CalculationType == CalculationType.Formula))
            .Concat(earnings.Where(c => c.CalculationType == CalculationType.PercentageOfGross));

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
