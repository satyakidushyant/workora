using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.LoansExpenses;

public class PayrollAdjustmentsTests
{
    private static PayrollAdjustments.DueInstalment Emi(int id, int month, decimal amount) =>
        new(id, new DateOnly(2026, month, 28), amount);

    [Fact]
    public void Nothing_to_adjust_leaves_the_totals_alone()
    {
        var outcome = PayrollAdjustments.Apply(50_000m, 5_000m, 45_000m, [], []);

        outcome.Gross.Should().Be(50_000m);
        outcome.Deductions.Should().Be(5_000m);
        outcome.Net.Should().Be(45_000m);
        outcome.Lines.Should().BeEmpty();
    }

    [Fact]
    public void Reimbursement_is_added_as_an_earning()
    {
        var outcome = PayrollAdjustments.Apply(50_000m, 5_000m, 45_000m,
            [new PayrollAdjustments.PayableClaim(1, 1_200m), new PayrollAdjustments.PayableClaim(2, 300m)], []);

        outcome.Gross.Should().Be(51_500m);
        outcome.Net.Should().Be(46_500m);
        outcome.ClaimIds.Should().Equal(1, 2);
        outcome.Lines.Should().ContainSingle(l => l.Code == PayrollAdjustments.ReimbursementCode && l.Type == ComponentType.Earning && l.Amount == 1_500m);
    }

    [Fact]
    public void Instalments_are_recovered_oldest_first()
    {
        var outcome = PayrollAdjustments.Apply(50_000m, 5_000m, 45_000m, [],
            [Emi(7, 5, 2_000m), Emi(3, 4, 2_000m)]);

        outcome.InstalmentIds.Should().Equal(3, 7);
        outcome.Deductions.Should().Be(9_000m);
        outcome.Net.Should().Be(41_000m);
        outcome.Lines.Should().ContainSingle(l => l.Code == PayrollAdjustments.LoanCode && l.Type == ComponentType.Deduction && l.Amount == 4_000m);
    }

    [Fact]
    public void Instalments_that_do_not_fit_in_take_home_pay_stay_due()
    {
        var outcome = PayrollAdjustments.Apply(10_000m, 1_000m, 9_000m, [],
            [Emi(1, 4, 5_000m), Emi(2, 5, 5_000m)]);

        outcome.InstalmentIds.Should().Equal(1);
        outcome.Net.Should().Be(4_000m);
    }

    [Fact]
    public void A_reimbursement_can_cover_an_instalment()
    {
        var outcome = PayrollAdjustments.Apply(3_000m, 0m, 3_000m,
            [new PayrollAdjustments.PayableClaim(1, 2_000m)], [Emi(1, 4, 5_000m)]);

        outcome.InstalmentIds.Should().Equal(1);
        outcome.Net.Should().Be(0m);
    }

    [Fact]
    public void Overtime_is_paid_at_twice_the_hourly_rate_of_basic()
    {
        // 26,000 basic -> 1,000 a day -> 125 an hour -> 250 an overtime hour.
        PayrollAdjustments.OvertimeAmount(26_000m, 3m).Should().Be(750m);
        PayrollAdjustments.OvertimeAmount(30_000m, 1.5m).Should().Be(432.69m);
        PayrollAdjustments.OvertimeAmount(0m, 3m).Should().Be(0m);

        var outcome = PayrollAdjustments.Apply(26_000m, 0m, 26_000m, [], [],
            [new PayrollAdjustments.PayableOvertime(4, 2m), new PayrollAdjustments.PayableOvertime(9, 1m)], 26_000m);

        outcome.OvertimePay.Should().Be(750m);
        outcome.OvertimeAmounts.Should().BeEquivalentTo(new Dictionary<int, decimal> { [4] = 500m, [9] = 250m });
        outcome.Gross.Should().Be(26_750m);
        outcome.Net.Should().Be(26_750m);
        outcome.Lines.Should().ContainSingle(l => l.Code == PayrollAdjustments.OvertimeCode && l.Type == ComponentType.Earning && l.Amount == 750m);
    }

    [Fact]
    public void Overtime_pay_can_cover_an_instalment()
    {
        var outcome = PayrollAdjustments.Apply(1_000m, 0m, 1_000m, [], [Emi(1, 4, 1_500m)],
            [new PayrollAdjustments.PayableOvertime(1, 8m)], 26_000m);

        outcome.InstalmentIds.Should().Equal(1);
        outcome.Net.Should().Be(1_500m);
    }
}
