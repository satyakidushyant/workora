using FluentAssertions;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.FieldTracking;

public class TravelAllowanceTests
{
    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December8 = new(2026, 12, 8);

    private static FieldVisit Visit(decimal km) =>
        FieldVisit.CheckIn(3, 7, "Client", "Demo", 18.5m, 73.8m, null, new DateTimeOffset(2026, 11, 10, 6, 0, 0, TimeSpan.Zero), km);

    private static ExpenseClaim Claim() =>
        ExpenseClaim.CreateTravelAllowance(3, 7, November, 100m, 8m, 800m, "Travel allowance");

    [Fact]
    public void Km_AddsTheVisitsAndRoundsToATenth()
    {
        TravelAllowance.Km(new[] { Visit(12.34m), Visit(7.71m) }).Should().Be(20.1m);
        TravelAllowance.Km(Array.Empty<FieldVisit>()).Should().Be(0m);
    }

    [Fact]
    public void Amount_IsKmTimesRateToThePaisa()
    {
        TravelAllowance.Amount(20.1m, 8.5m).Should().Be(170.85m);
        TravelAllowance.Amount(0.3m, 0.55m).Should().Be(0.17m);
    }

    [Fact]
    public void Range_IsTheWholeMonth()
    {
        TravelAllowance.Range(new DateOnly(2027, 2, 1)).Should().Be((new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 28)));
        TravelAllowance.Label(November).Should().Be("November 2026");
    }

    [Fact]
    public void WhyNot_IsNullForAFinishedMonthWithKmAndNoClaim()
    {
        TravelAllowance.WhyNot(November, December8, 8m, 20m, null).Should().BeNull();
    }

    [Fact]
    public void WhyNot_SaysOffWhenTheCompanyPaysNoAllowance()
    {
        TravelAllowance.WhyNot(November, December8, 0m, 20m, null).Should().Be(FieldTrackingMessages.TravelAllowanceOff);
    }

    [Fact]
    public void WhyNot_WaitsForTheMonthToEnd()
    {
        TravelAllowance.WhyNot(new DateOnly(2026, 12, 1), December8, 8m, 20m, null).Should().Be(FieldTrackingMessages.TravelMonthNotOver);
        TravelAllowance.WhyNot(new DateOnly(2027, 1, 1), December8, 8m, 20m, null).Should().Be(FieldTrackingMessages.TravelMonthNotOver);
    }

    [Fact]
    public void WhyNot_RefusesASecondClaimAndAMonthWithoutKm()
    {
        TravelAllowance.WhyNot(November, December8, 8m, 20m, Claim()).Should().Be(FieldTrackingMessages.TravelAlreadyClaimed);
        TravelAllowance.WhyNot(November, December8, 8m, 0m, null).Should().Be(FieldTrackingMessages.TravelNothingToClaim);
    }

    [Fact]
    public void Standing_PrefersAClaimThatIsNotRejected()
    {
        var rejected = Claim();
        rejected.Reject("Wrong month");
        var open = Claim();

        TravelAllowance.Standing(new[] { rejected, open }).Should().BeSameAs(open);
        TravelAllowance.Standing(new[] { rejected }).Should().BeSameAs(rejected);
        TravelAllowance.Standing(Array.Empty<ExpenseClaim>()).Should().BeNull();
    }

    [Fact]
    public void ClaimLabel_ReadsLikeTheExpensePages()
    {
        TravelAllowance.ClaimLabel(ExpenseStatus.FinanceApproved).Should().Be("Approved for payment");
        TravelAllowance.ClaimLabel(ExpenseStatus.Submitted).Should().Be("Submitted");
    }

    [Fact]
    public void Description_NamesTheMonthKmVisitsAndRate()
    {
        TravelAllowance.Description(November, 123.4m, 12, 8m)
            .Should().Be("Travel allowance for November 2026: 123.4 km on 12 visits at 8.00 per km");
    }

    [Fact]
    public void CreateTravelAllowance_IsASubmittedTravelClaimDatedTheMonthsLastDay()
    {
        var claim = ExpenseClaim.CreateTravelAllowance(3, 7, new DateOnly(2026, 11, 15), 100m, 8m, 800m, "Travel allowance");

        claim.Category.Should().Be(ExpenseCategory.Travel);
        claim.Status.Should().Be(ExpenseStatus.Submitted);
        claim.ExpenseDate.Should().Be(new DateOnly(2026, 11, 30));
        claim.TravelMonth.Should().Be(November);
        claim.TravelKm.Should().Be(100m);
        claim.TravelRatePerKm.Should().Be(8m);
        claim.Amount.Should().Be(800m);
        claim.HasReceipt.Should().BeFalse();
    }
}
