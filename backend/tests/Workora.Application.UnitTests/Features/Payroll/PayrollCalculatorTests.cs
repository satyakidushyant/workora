using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Validators;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayrollCalculatorTests
{
    private static PayrollCalculator.ComponentInput Comp(string code, ComponentType type, CalculationType calc, decimal value) =>
        new(code, code, type, calc, value);

    [Fact]
    public void Full_month_works_out_earnings_then_deductions()
    {
        var result = PayrollCalculator.Calculate(30000m, new[]
        {
            Comp("HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, 40),
            Comp("BONUS", ComponentType.Earning, CalculationType.PercentageOfGross, 10),
            Comp("CONV", ComponentType.Earning, CalculationType.Fixed, 1600),
            Comp("PF", ComponentType.Deduction, CalculationType.PercentageOfBasic, 12),
            Comp("PT", ComponentType.Deduction, CalculationType.Fixed, 200),
            Comp("TDS", ComponentType.Deduction, CalculationType.PercentageOfGross, 5)
        }, 31, 31);

        // 30000 + 12000 + 1600 = 43600, bonus 10% of that = 4360
        result.Gross.Should().Be(47960m);
        // PF 3600 + PT 200 + TDS 5% of 47960 (2398)
        result.Deductions.Should().Be(6198m);
        result.Net.Should().Be(41762m);
        result.Lines.Select(l => l.Code).Should().Equal("BASIC", "HRA", "CONV", "BONUS", "PF", "PT", "TDS");
    }

    [Fact]
    public void Joining_mid_month_prorates_basic_and_fixed_earnings_but_not_fixed_deductions()
    {
        var (paid, days) = PayrollCalculator.PaidDays(2026, 11, new DateOnly(2026, 11, 16), null);
        paid.Should().Be(15);
        days.Should().Be(30);

        var result = PayrollCalculator.Calculate(30000m, new[]
        {
            Comp("CONV", ComponentType.Earning, CalculationType.Fixed, 1600),
            Comp("PT", ComponentType.Deduction, CalculationType.Fixed, 200)
        }, paid, days);

        result.Lines.Single(l => l.Code == "BASIC").Amount.Should().Be(15000m);
        result.Lines.Single(l => l.Code == "CONV").Amount.Should().Be(800m);
        result.Lines.Single(l => l.Code == "PT").Amount.Should().Be(200m);
        result.Net.Should().Be(15600m);
    }

    [Theory]
    [InlineData("2026-12-01", null, 0)]        // joins next month
    [InlineData("2025-01-01", "2026-10-31", 0)] // left last month
    [InlineData("2025-01-01", "2026-11-10", 10)] // leaves on the 10th
    [InlineData("2025-01-01", null, 30)]
    public void Paid_days_follow_employment_dates(string hire, string? end, int expected)
    {
        var (paid, _) = PayrollCalculator.PaidDays(2026, 11, DateOnly.Parse(hire), end == null ? null : DateOnly.Parse(end));
        paid.Should().Be(expected);
    }

    [Fact]
    public void Net_pay_is_never_below_zero()
    {
        var result = PayrollCalculator.Calculate(1000m, new[]
        {
            Comp("LOAN", ComponentType.Deduction, CalculationType.Fixed, 5000)
        }, 30, 30);

        result.Net.Should().Be(0m);
    }

    [Theory]
    [InlineData("BASIC", CalculationType.Fixed, 100, false)]
    [InlineData("HRA", CalculationType.PercentageOfBasic, 101, false)]
    [InlineData("HRA", CalculationType.Fixed, 5000, true)]
    [InlineData("H R A", CalculationType.Fixed, 10, false)]
    public void Component_rules(string code, CalculationType calc, decimal value, bool valid)
    {
        var dto = new CreateSalaryComponentDto("Name", code, ComponentType.Earning, calc, value, true);
        new SalaryComponentRules().Validate(dto).IsValid.Should().Be(valid);
    }

    [Fact]
    public void Duplicate_component_codes_are_refused()
    {
        var list = new[]
        {
            new CreateSalaryComponentDto("A", "hra", ComponentType.Earning, CalculationType.Fixed, 1, true),
            new CreateSalaryComponentDto("B", "HRA", ComponentType.Earning, CalculationType.Fixed, 1, true)
        };
        SalaryComponentRules.HaveUniqueCodes(list).Should().BeFalse();
    }
}
