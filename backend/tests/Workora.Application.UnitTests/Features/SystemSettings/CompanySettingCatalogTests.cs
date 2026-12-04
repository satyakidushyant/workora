using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SystemSettings.Common;
using Xunit;

namespace Workora.Application.UnitTests.Features.SystemSettings;

public class CompanySettingCatalogTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(999, "999")]
    [InlineData(1000, "1,000")]
    [InlineData(500000, "5,00,000")]
    [InlineData(10000000, "1,00,00,000")]
    [InlineData(1500.5, "1,500.5")]
    public void Amounts_use_indian_grouping(decimal value, string text) => CompanySettingCatalog.Amount(value).Should().Be(text);

    [Fact]
    public void A_missing_unreadable_or_out_of_range_value_reads_as_the_default()
    {
        var s = CompanySettingCatalog.OvertimeDaysBack;
        s.Read(null).Should().Be(60m);
        s.Read("abc").Should().Be(60m);
        s.Read("0").Should().Be(60m);
        s.Read("30.5").Should().Be(60m);
        s.Read("30").Should().Be(30m);
        CompanySettingCatalog.OvertimeRate.Read("1.5").Should().Be(1.5m);
        CompanySetting.Store(1.50m).Should().Be("1.5");
    }

    [Fact]
    public void Defaults_are_the_rules_that_applied_before_settings_and_lie_within_bounds()
    {
        CompanySettingCatalog.OvertimeRate.Default.Should().Be(PayrollAdjustments.OvertimeMultiplier);
        CompanySettingCatalog.ExpenseMaxClaim.Default.Should().Be(500_000m);
        CompanySettingCatalog.LoanMaxAmount.Default.Should().Be(1_000_000m);
        CompanySettingCatalog.LoanMaxTenure.Default.Should().Be(60m);
        CompanySettingCatalog.OfferLinkDays.Default.Should().Be(7m);
        CompanySettingCatalog.All.Should().OnlyContain(s => s.Allows(s.Default));
        CompanySettingCatalog.All.Select(s => s.Key).Should().OnlyHaveUniqueItems();
        CompanySettingCatalog.Find("LOANS.MAXAMOUNT").Should().Be(CompanySettingCatalog.LoanMaxAmount);
        CompanySettingCatalog.Find("WeeklyOffPolicy").Should().BeNull();
    }

    [Fact]
    public void Overtime_is_paid_at_the_company_rate()
    {
        // 26,000 basic: 1,000 a day, 125 an hour.
        PayrollAdjustments.OvertimeAmount(26_000m, 2m).Should().Be(500m);
        PayrollAdjustments.OvertimeAmount(26_000m, 2m, 1.5m).Should().Be(375m);
        PayrollAdjustments.Apply(0m, 0m, 0m, [], [], [new PayrollAdjustments.PayableOvertime(1, 2m)], 26_000m, 1.5m)
            .OvertimeAmounts[1].Should().Be(375m);
    }
}
