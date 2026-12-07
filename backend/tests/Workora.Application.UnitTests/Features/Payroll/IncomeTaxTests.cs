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

    [Fact]
    public void Later_months_take_off_what_was_already_deducted()
    {
        var month = new IncomeTax.Pay(150_000m, 75_000m, 30_000m, 200m);
        var paid = month.Times(9);

        // January: the same 150,800 for the year, 9 x 12,567 already deducted, 3 months left
        IncomeTax.Monthly(TaxRegime.New, paid, month, 1, 113_103m, null).Should().Be(12_566m);
        IncomeTax.Monthly(TaxRegime.New, paid, month, 1, 200_000m, null).Should().Be(0m);
    }

    [Fact]
    public void Income_within_the_rebate_pays_nothing()
    {
        var month = new IncomeTax.Pay(100_000m, 50_000m, 20_000m, 200m);
        IncomeTax.Monthly(TaxRegime.New, IncomeTax.Pay.None, month, 4, 0m, null).Should().Be(0m);
    }
}
