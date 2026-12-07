using FluentAssertions;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.Queries;
using Workora.Application.Features.Compliance.Validators;

namespace Workora.Application.UnitTests.Features.Compliance;

public class GratuityAndBonusTests
{
    [Theory]
    [InlineData("2020-01-15", "2025-01-14", 4, 11, 5)]
    [InlineData("2020-01-15", "2025-01-15", 5, 0, 5)]
    [InlineData("2020-01-15", "2025-07-15", 5, 6, 5)]
    [InlineData("2020-01-15", "2025-07-16", 5, 6, 6)]
    [InlineData("2020-01-15", "2025-08-15", 5, 7, 6)]
    [InlineData("2024-03-31", "2024-04-30", 0, 1, 0)]
    [InlineData("2026-01-01", "2025-12-31", 0, 0, 0)]
    public void Counts_service_with_a_part_year_over_six_months_as_a_year(string hire, string asOf, int years, int months, int counted)
    {
        var s = GratuityRules.ServiceOn(DateOnly.Parse(hire), DateOnly.Parse(asOf));
        s.Years.Should().Be(years);
        s.Months.Should().Be(months);
        s.CountedYears.Should().Be(counted);
    }

    [Fact]
    public void Gratuity_is_fifteen_days_basic_a_year_within_the_ceiling()
    {
        GratuityRules.Amount(26_000m, 5).Should().Be(75_000m);
        GratuityRules.Amount(52_000m, 7).Should().Be(210_000m);
        GratuityRules.Amount(500_000m, 30).Should().Be(GratuityRules.Ceiling);
        GratuityRules.Amount(26_000m, 0).Should().Be(0m);
    }

    [Fact]
    public void Gratuity_is_payable_after_five_completed_years()
    {
        GratuityRules.IsPayable(new GratuityRules.Service(4, 11, 5)).Should().BeFalse();
        GratuityRules.IsPayable(new GratuityRules.Service(5, 0, 5)).Should().BeTrue();
    }

    [Theory]
    [InlineData(5_000.0, 5_000.0)]
    [InlineData(15_000.0, 7_000.0)]
    [InlineData(21_000.0, 7_000.0)]
    [InlineData(21_001.0, null)]
    [InlineData(0.0, null)]
    public void A_month_counts_for_bonus_up_to_21000_basic_with_wages_up_to_7000(double basic, double? wages)
    {
        BonusRules.MonthWages((decimal)basic).Should().Be(wages == null ? null : (decimal)wages.Value);
    }

    [Fact]
    public void Bonus_is_the_rate_of_the_years_bonus_wages()
    {
        BonusRules.Bonus(84_000m, 8.33m).Should().Be(6_997m);
        BonusRules.Bonus(84_000m, 20m).Should().Be(16_800m);
    }

    [Theory]
    [InlineData(2025, 8.33, true)]
    [InlineData(2025, 20.0, true)]
    [InlineData(2025, 8.0, false)]
    [InlineData(2025, 21.0, false)]
    [InlineData(1999, 10.0, false)]
    public void The_bonus_rate_is_8_33_to_20_percent(int year, double rate, bool valid)
    {
        new GetBonusReportQueryValidator().Validate(new GetBonusReportQuery(year, (decimal)rate)).IsValid.Should().Be(valid);
    }

    [Fact]
    public void The_gratuity_date_must_be_real()
    {
        new GetGratuityReportQueryValidator().Validate(new GetGratuityReportQuery(null)).IsValid.Should().BeTrue();
        new GetGratuityReportQueryValidator().Validate(new GetGratuityReportQuery(new DateOnly(1990, 1, 1))).IsValid.Should().BeFalse();
    }
}
