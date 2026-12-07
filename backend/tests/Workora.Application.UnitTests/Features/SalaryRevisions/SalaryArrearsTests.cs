using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SalaryRevisions.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Xunit;

namespace Workora.Application.UnitTests.Features.SalaryRevisions;

public class SalaryArrearsTests
{
    private static readonly IReadOnlyList<PayrollCalculator.ComponentInput> Hra = new[]
    {
        new PayrollCalculator.ComponentInput("HRA", "HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, 40m),
        new PayrollCalculator.ComponentInput("PF", "PF", ComponentType.Deduction, CalculationType.PercentageOfBasic, 12m)
    };

    [Fact]
    public void Each_paid_month_is_owed_the_difference_in_salary_earnings_for_the_days_paid()
    {
        var arrears = SalaryRevisionRules.Arrears(new[]
        {
            new SalaryRevisionRules.PaidMonth(2026, 7, 31m),
            new SalaryRevisionRules.PaidMonth(2026, 6, 15m),
            new SalaryRevisionRules.PaidMonth(2026, 6, 15m)
        }, 30_000m, Hra, 33_000m, Hra);

        arrears.Select(a => (a.Year, a.Month, a.PaidGross, a.RevisedGross, a.Amount)).Should().Equal(
            (2026, 6, 21_000m, 23_100m, 2_100m),
            (2026, 7, 42_000m, 46_200m, 4_200m));
    }

    [Fact]
    public void A_move_that_pays_less_owes_nothing()
    {
        SalaryRevisionRules.Arrears(new[] { new SalaryRevisionRules.PaidMonth(2026, 6, 30m) }, 30_000m, Hra, 30_000m,
            Array.Empty<PayrollCalculator.ComponentInput>()).Should().BeEmpty();
    }

    [Fact]
    public void A_raise_reaches_back_twelve_months_from_the_first_of_this_month()
    {
        SalaryRevisionRules.EarliestArrearsDay(new DateOnly(2026, 6, 10)).Should().Be(new DateOnly(2025, 6, 1));
        SalaryRevisionRules.MonthsText(new[] { (2026, 7), (2025, 12) }).Should().Be("December 2025, July 2026");
    }

    [Fact]
    public void Payroll_pays_arrears_as_an_earning()
    {
        var outcome = PayrollAdjustments.Apply(40_000m, 4_000m, 36_000m, Array.Empty<PayrollAdjustments.PayableClaim>(),
            Array.Empty<PayrollAdjustments.DueInstalment>(), arrears: new[] { new PayrollAdjustments.PayableArrear(7, 2_100m), new PayrollAdjustments.PayableArrear(3, 4_200m) });

        outcome.Gross.Should().Be(46_300m);
        outcome.Net.Should().Be(42_300m);
        outcome.ArrearIds.Should().Equal(3, 7);
        outcome.Lines.Should().ContainSingle(l => l.Code == PayrollAdjustments.ArrearsCode && l.Amount == 6_300m && l.Type == ComponentType.Earning);
    }

    [Fact]
    public void An_arrear_records_the_run_that_paid_it_until_that_run_is_cancelled()
    {
        var arrear = SalaryArrear.Create(1, 2, 2026, 6, 30m, 42_000m, 46_200m, DateTimeOffset.UnixEpoch);
        arrear.Amount.Should().Be(4_200m);
        arrear.Period.Should().Be(2026 * 12 + 6);

        arrear.MarkAsPaid(9);
        arrear.PayrollRunId.Should().Be(9);
        arrear.UndoPayment();
        arrear.PayrollRunId.Should().BeNull();
    }
}
