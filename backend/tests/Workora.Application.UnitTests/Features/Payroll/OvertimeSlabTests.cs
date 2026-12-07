using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SystemSettings.Common;
using Xunit;
using static Workora.Application.Features.Payroll.Common.PayrollAdjustments;

namespace Workora.Application.UnitTests.Features.Payroll;

public class OvertimeSlabTests
{
    // 26,000 basic: 1,000 a day, 125 an hour.
    private const decimal Basic = 26_000m;
    private static readonly DateOnly Monday = new(2026, 11, 2);

    [Fact]
    public void Without_slabs_every_hour_is_paid_at_the_overtime_rate()
    {
        var amounts = OvertimeAmounts(Basic, [new PayableOvertime(1, 3m, Monday), new PayableOvertime(2, 2m, Monday, DayOff: true)], new OvertimeRules(2m));

        amounts.Should().BeEquivalentTo(new Dictionary<int, decimal> { [1] = 750m, [2] = 500m });
    }

    [Fact]
    public void Hours_after_the_first_ones_of_a_day_are_paid_at_the_higher_rate()
    {
        var rules = new OvertimeRules(1.5m, FirstRateHours: 2m, HigherRate: 2m);

        // 2 h at 1.5 (375) + 1 h at 2 (250).
        OvertimeAmounts(Basic, [new PayableOvertime(1, 3m, Monday)], rules)[1].Should().Be(625m);

        // Two requests on one day share the first hours, in id order; another day starts again.
        var amounts = OvertimeAmounts(Basic,
            [new PayableOvertime(5, 1m, Monday), new PayableOvertime(3, 1.5m, Monday), new PayableOvertime(4, 1m, Monday.AddDays(1))], rules);
        amounts.Should().BeEquivalentTo(new Dictionary<int, decimal> { [3] = 281.25m, [5] = 218.75m, [4] = 187.5m });
    }

    [Fact]
    public void A_higher_rate_of_zero_keeps_the_overtime_rate()
    {
        OvertimeAmounts(Basic, [new PayableOvertime(1, 3m, Monday)], new OvertimeRules(2m, FirstRateHours: 1m))[1].Should().Be(750m);
    }

    [Fact]
    public void Days_off_and_holidays_have_their_own_rate_for_every_hour()
    {
        var rules = new OvertimeRules(1.5m, FirstRateHours: 2m, HigherRate: 2m, DayOffRate: 3m);

        OvertimeAmounts(Basic, [new PayableOvertime(1, 4m, Monday, DayOff: true)], rules)[1].Should().Be(1_500m);

        // With no day-off rate, a day off is priced like any other day.
        OvertimeAmounts(Basic, [new PayableOvertime(1, 4m, Monday, DayOff: true)], rules with { DayOffRate = 0m })[1].Should().Be(875m);
    }

    [Fact]
    public void Payroll_applies_the_rules_and_no_basic_pays_nothing()
    {
        Apply(0m, 0m, 0m, [], [], [new PayableOvertime(1, 3m, Monday)], Basic, new OvertimeRules(1.5m, 2m, 2m)).OvertimeAmounts[1].Should().Be(625m);
        OvertimeAmounts(0m, [new PayableOvertime(1, 3m, Monday)], new OvertimeRules(2m)).Should().BeEmpty();
    }

    [Fact]
    public void The_slab_settings_take_zero_for_off_and_otherwise_their_range()
    {
        var hours = CompanySettingCatalog.OvertimeFirstRateHours;
        hours.Allows(0m).Should().BeTrue();
        hours.Allows(0.25m).Should().BeFalse();
        hours.Allows(2m).Should().BeTrue();
        CompanySettingCatalog.OvertimeHigherRate.Allows(0.5m).Should().BeFalse();
        CompanySettingCatalog.OvertimeDayOffRate.Read("3").Should().Be(3m);
        CompanySettingCatalog.OvertimeDayOffRate.Read(null).Should().Be(0m);
        CompanySettingCatalog.OvertimeRate.Allows(0m).Should().BeFalse();
    }
}
