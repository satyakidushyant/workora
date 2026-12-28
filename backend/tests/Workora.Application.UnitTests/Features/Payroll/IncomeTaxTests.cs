using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Payroll;

public class IncomeTaxTests
{
    [Theory]
    [InlineData(4, 12)]
    [InlineData(12, 4)]
    [InlineData(1, 3)]
    [InlineData(3, 1)]
    public void Counts_the_months_left_in_the_financial_year(int month, int left)
    {
        IncomeTax.MonthsLeft(month).Should().Be(left);
    }

    [Theory]
    [InlineData(TaxRegime.New, 1_200_000, 0)]
    [InlineData(TaxRegime.New, 1_250_000, 52_000)]
    [InlineData(TaxRegime.New, 1_600_000, 124_800)]
    [InlineData(TaxRegime.Old, 500_000, 0)]
    [InlineData(TaxRegime.Old, 1_000_000, 117_000)]
    [InlineData(TaxRegime.Old, 6_000_000, 1_844_700)]
    public void Taxes_the_year_by_slab_with_rebate_surcharge_and_cess(TaxRegime regime, double taxable, double expected)
    {
        IncomeTax.AnnualTax(regime, (decimal)taxable).Should().Be((decimal)expected);
    }

    [Fact]
    public void Hra_exemption_is_the_least_of_three()
    {
        IncomeTax.HraExemption(120_000m, 300_000m, 180_000m).Should().Be(120_000m);
        IncomeTax.HraExemption(240_000m, 600_000m, 240_000m).Should().Be(180_000m);
        IncomeTax.HraExemption(240_000m, 600_000m, 0m).Should().Be(0m);
    }

    [Fact]
    public void The_new_regime_takes_only_the_standard_deduction()
    {
        var year = new IncomeTax.Pay(1_200_000m, 600_000m, 240_000m, 2_500m);
        IncomeTax.Taxable(TaxRegime.New, year, new IncomeTax.Declared(150_000m, 25_000m, 240_000m, 0m, 0m)).Should().Be(1_125_000m);
    }

    [Fact]
    public void The_old_regime_takes_declared_deductions_within_their_limits()
    {
        var year = new IncomeTax.Pay(1_200_000m, 600_000m, 240_000m, 2_500m);
        var declared = new IncomeTax.Declared(200_000m, 30_000m, 240_000m, 0m, 0m);

        // 50,000 standard + 2,500 PT + 150,000 (80C capped) + 30,000 (80D) + 180,000 HRA exemption
        IncomeTax.Taxable(TaxRegime.Old, year, declared).Should().Be(787_500m);
    }

    [Fact]
    public void April_spreads_the_projected_years_tax_over_twelve_months()
    {
        var month = new IncomeTax.Pay(150_000m, 75_000m, 30_000m, 200m);

        // 1,800,000 - 75,000 = 1,725,000 taxable; 145,000 tax + 4% cess = 150,800; / 12
        IncomeTax.Monthly(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null).Should().Be(12_567m);
    }

    [Theory]
    [InlineData(39_000, 0, false)]      // 393,000 taxable: within the tax-free 4 lakh
    [InlineData(40_000, 6_750, true)]   // 405,000 taxable: 20% is 81,000 a year, although the rebate makes the normal tax nil
    [InlineData(100_000, 18_750, true)] // 1,125,000 taxable: 225,000 a year, no cess
    [InlineData(150_000, 28_750, true)] // 1,725,000 taxable: 345,000 a year against 150,800
    public void Without_a_pan_the_month_pays_20_percent_of_its_taxable_income(int wages, int tax, bool atRate)
    {
        var month = new IncomeTax.Pay(wages, wages * 0.5m, 0m, 0m);
        IncomeTax.MonthlyWithoutPan(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null).Should().Be(((decimal)tax, atRate));
    }

    [Fact]
    public void Without_a_pan_the_normal_tax_stands_when_it_is_above_20_percent()
    {
        var month = new IncomeTax.Pay(600_000m, 300_000m, 0m, 0m);
        var normal = IncomeTax.Monthly(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null);
        IncomeTax.MonthlyWithoutPan(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null).Should().Be((normal, false));
    }

    [Fact]
    public void Without_a_pan_earlier_months_are_not_caught_up_and_the_year_never_passes_20_percent()
    {
        var month = new IncomeTax.Pay(100_000m, 50_000m, 0m, 0m);
        // December, nothing deducted for eight months: this month's own share only.
        IncomeTax.MonthlyWithoutPan(TaxRegime.New, month.Times(8), month, 12, 0m, null).Should().Be((18_750m, true));
        // 220,000 of the year's 225,000 already deducted.
        IncomeTax.MonthlyWithoutPan(TaxRegime.New, month.Times(8), month, 12, 220_000m, null).Tax.Should().Be(5_000m);
        IncomeTax.MonthlyWithoutPan(TaxRegime.New, month.Times(8), month, 12, 230_000m, null).Tax.Should().Be(0m);
    }

    [Fact]
    public void Without_a_pan_a_declaration_still_lowers_the_taxable_income()
    {
        var month = new IncomeTax.Pay(50_000m, 25_000m, 0m, 0m);
        // Old regime: 600,000 - 50,000 - 150,000 = 400,000 taxable; 80,000 a year.
        IncomeTax.MonthlyWithoutPan(TaxRegime.Old, IncomeTax.Pay.None, month, 4, 0m, new IncomeTax.Declared(150_000m, 0m, 0m, 0m, 0m))
            .Should().Be((6_667m, true));
    }

    [Fact]
    public void Later_months_take_off_what_was_already_deducted()
    {
        var month = new IncomeTax.Pay(150_000m, 75_000m, 30_000m, 200m);
        var paid = month.Times(9);

        // January: the same 150,800 for the year, 9 x 12,567 already deducted, 3 months left
        IncomeTax.Monthly(TaxRegime.New, paid, month, 1, 113_103m, null).Should().Be(12_566m);
        IncomeTax.Monthly(TaxRegime.New, paid, month, 1, 200_000m, null).Should().Be(0m);
    }

    [Theory]
    [InlineData(TaxRegime.New, 5_000_000, 1_123_200)]
    [InlineData(TaxRegime.New, 5_100_000, 1_227_200)] // 10% surcharge would add 1,11,000 for 1,00,000 more income
    [InlineData(TaxRegime.New, 6_000_000, 1_578_720)] // past the relief: 13,80,000 + 10% + cess
    [InlineData(TaxRegime.Old, 5_010_000, 1_375_400)]
    [InlineData(TaxRegime.New, 10_010_000, 2_961_920)]
    [InlineData(TaxRegime.New, 60_000_000, 22_854_000)] // no higher rate above 5 crore under the new regime
    public void Just_above_a_surcharge_step_the_extra_tax_never_exceeds_the_extra_income(TaxRegime regime, double taxable, double expected)
    {
        IncomeTax.AnnualTax(regime, (decimal)taxable).Should().Be((decimal)expected);
    }

    [Theory]
    [InlineData(null, 2026, 0.40)]
    [InlineData(RentCity.Mumbai, 2025, 0.50)]
    [InlineData(RentCity.Pune, 2025, 0.40)]
    [InlineData(RentCity.Pune, 2026, 0.50)]
    public void Hra_counts_half_the_basic_in_the_cities_named_for_the_year(RentCity? city, int year, double rate)
    {
        IncomeTax.HraRate(city, year).Should().Be((decimal)rate);
        IncomeTax.HraExemption(600_000m, 1_200_000m, 720_000m, (decimal)rate).Should().Be(rate > 0.45 ? 600_000m : 480_000m);
    }

    [Theory]
    [InlineData("UNIFORM", ComponentType.Earning, false, true)]
    [InlineData("UNIFORM", ComponentType.Earning, true, false)]
    [InlineData("HRA", ComponentType.Earning, false, false)]
    [InlineData("lta", ComponentType.Earning, false, false)]
    [InlineData("PF", ComponentType.Deduction, false, false)]
    public void Only_earnings_marked_not_taxable_are_left_out(string code, ComponentType type, bool taxable, bool leftOut)
    {
        var c = new PayrollCalculator.ComponentInput(code, code, type, CalculationType.Fixed, 3_100m, IsTaxable: taxable);
        IncomeTax.IsLeftOut(c).Should().Be(leftOut);

        // Prorated like the pay itself.
        PayrollCalculator.Calculate(31_000m, new[] { c }, 10m, 31).NonTaxable.Should().Be(leftOut ? 1_000m : 0m);
    }

    [Theory]
    [InlineData(TaxRegime.New)]
    [InlineData(TaxRegime.Old)]
    public void Pay_marked_not_taxable_is_left_out_under_both_regimes(TaxRegime regime)
    {
        var with = new IncomeTax.Pay(1_800_000m, 1_000_000m, 0m, 2_500m, 240_000m);
        var without = new IncomeTax.Pay(1_560_000m, 1_000_000m, 0m, 2_500m);
        IncomeTax.Taxable(regime, with, null).Should().Be(IncomeTax.Taxable(regime, without, null));
    }

    [Fact]
    public void An_earlier_employers_pay_and_tax_count_with_one_standard_deduction()
    {
        var month = new IncomeTax.Pay(100_000m, 50_000m, 20_000m, 200m);
        var declared = new IncomeTax.Declared(0m, 0m, 0m, 0m, 0m, EarlierIncome: 600_000m, EarlierTax: 50_000m);

        // 1,200,000 + 600,000 - 75,000 = 1,725,000 taxable; 150,800 tax less 50,000 = 100,800; / 12
        IncomeTax.Monthly(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, declared).Should().Be(8_400m);
        IncomeTax.Compute(TaxRegime.New, month.Times(12), declared).Salaries.Should().Be(1_725_000m);
    }

    [Fact]
    public void Income_within_the_rebate_pays_nothing()
    {
        var month = new IncomeTax.Pay(100_000m, 50_000m, 20_000m, 200m);
        IncomeTax.Monthly(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null).Should().Be(0m);
    }
}
