using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayFormulaTests
{
    private static readonly Dictionary<string, decimal> Values = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BASIC"] = 30_000m, ["PAID_DAYS"] = 15m, ["MONTH_DAYS"] = 30m, ["HRA"] = 12_000m
    };

    [Theory]
    [InlineData("BASIC * 0.4", 12_000)]
    [InlineData("1600 * PAID_DAYS / MONTH_DAYS", 800)]
    [InlineData("MIN(BASIC * 0.12, 1800)", 1_800)]
    [InlineData("MAX(0, 50000 - BASIC - HRA)", 8_000)]
    [InlineData("IF(BASIC > 21000, 0, 100)", 0)]
    [InlineData("IF(BASIC <= 21000, 0, 100)", 100)]
    [InlineData("ROUND(BASIC / 7)", 4_286)]
    [InlineData("ROUND(BASIC / 7, 2)", 4_285.71)]
    [InlineData("-(2 + 3) * 2", -10)]
    [InlineData("FLOOR(2.7) + CEIL(2.1) + ABS(-1)", 6)]
    [InlineData("basic / 0", 0)]
    [InlineData("UNKNOWN + 1", 1)]
    public void Works_out_arithmetic_functions_and_names(string formula, double expected)
    {
        PayFormula.Evaluate(formula, Values).Should().Be((decimal)expected);
    }

    [Theory]
    [InlineData("", PayFormulaMessages.EnterFormula)]
    [InlineData("BASIC *", PayFormulaMessages.Incomplete)]
    [InlineData("(BASIC", PayFormulaMessages.Incomplete)]
    [InlineData("BASIC $ 2", "Check the formula near \"$\".")]
    [InlineData("BASIC 2", "Check the formula near \"2\".")]
    [InlineData("SQRT(BASIC)", "SQRT is not a function here. Use MIN, MAX, ROUND, FLOOR, CEIL, ABS or IF.")]
    [InlineData("IF(BASIC, 1)", "IF takes a condition, a value if true and a value if false.")]
    public void Says_what_is_wrong(string formula, string message)
    {
        PayFormula.Problem(formula, PayFormula.AlwaysKnown, false).Should().Be(message);
    }

    [Fact]
    public void Names_must_be_known_and_not_the_line_itself_and_the_formula_short()
    {
        PayFormula.Problem("GROSS * 0.01", PayFormula.AlwaysKnown, false).Should()
            .Be(string.Format(PayFormulaMessages.UnknownNameFormat, "GROSS", string.Empty));
        PayFormula.Problem("SPECIAL + 1", PayFormula.AlwaysKnown.Append("SPECIAL"), false, "special").Should()
            .Be(string.Format(PayFormulaMessages.OwnCodeFormat, "SPECIAL"));
        PayFormula.Problem(new string('1', 301), PayFormula.AlwaysKnown, false).Should()
            .Be(string.Format(PayFormulaMessages.TooLongFormat, 300));
    }

    [Fact]
    public void A_structure_formula_may_use_only_lines_worked_out_before_it()
    {
        var lines = new[]
        {
            new PayFormula.Line("HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, null),
            new PayFormula.Line("SPECIAL", ComponentType.Earning, CalculationType.Formula, "MAX(0, 50000 - BASIC - HRA - CONV)"),
            new PayFormula.Line("CONV", ComponentType.Earning, CalculationType.Formula, "1600"),
            new PayFormula.Line("BONUS", ComponentType.Earning, CalculationType.PercentageOfGross, null),
            new PayFormula.Line("ESI", ComponentType.Deduction, CalculationType.Formula, "IF(GROSS > 21000, 0, GROSS * 0.0075) + BONUS + PF"),
            new PayFormula.Line("PF", ComponentType.Deduction, CalculationType.PercentageOfBasic, null),
            new PayFormula.Line("LWF", ComponentType.Deduction, CalculationType.Formula, "GROSS * BONUS")
        };

        var problems = PayFormula.StructureProblems(lines);

        problems.Select(p => p.Index).Should().Equal(1);
        problems.Single().Message.Should().StartWith("CONV is not known here");
    }

    [Fact]
    public void Payroll_works_out_formula_lines_in_order_and_never_below_zero()
    {
        var components = new[]
        {
            new PayrollCalculator.ComponentInput("HRA", "HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, 40m),
            new PayrollCalculator.ComponentInput("Conveyance", "CONV", ComponentType.Earning, CalculationType.Formula, 0m, "1600 * PAID_DAYS / MONTH_DAYS"),
            new PayrollCalculator.ComponentInput("Special", "SPECIAL", ComponentType.Earning, CalculationType.Formula, 0m, "MAX(0, 50000 * PAID_DAYS / MONTH_DAYS - BASIC - HRA - CONV)"),
            new PayrollCalculator.ComponentInput("PF", "PF", ComponentType.Deduction, CalculationType.Formula, 0m, "MIN(BASIC * 0.12, 1800)"),
            new PayrollCalculator.ComponentInput("ESI", "ESI", ComponentType.Deduction, CalculationType.Formula, 0m, "IF(GROSS > 21000, 0, ROUND(GROSS * 0.0075, 2))"),
            new PayrollCalculator.ComponentInput("Refund", "REFUND", ComponentType.Deduction, CalculationType.Formula, 0m, "PF - 5000")
        };

        var full = PayrollCalculator.Calculate(30_000m, components, 30m, 30);
        full.Lines.Select(l => (l.Code, l.Amount)).Should().Equal(
            ("BASIC", 30_000m), ("HRA", 12_000m), ("CONV", 1_600m), ("SPECIAL", 6_400m), ("PF", 1_800m), ("ESI", 0m), ("REFUND", 0m));
        full.Gross.Should().Be(50_000m);
        full.Deductions.Should().Be(1_800m);

        var half = PayrollCalculator.Calculate(30_000m, components, 15m, 30);
        half.Lines.Single(l => l.Code == "CONV").Amount.Should().Be(800m);
        half.Lines.Single(l => l.Code == "SPECIAL").Amount.Should().Be(3_200m);

        var low = PayrollCalculator.Calculate(12_000m, components, 30m, 30);
        low.Lines.Single(l => l.Code == "SPECIAL").Amount.Should().Be(31_600m);
        low.Lines.Single(l => l.Code == "PF").Amount.Should().Be(1_440m);
    }
}
