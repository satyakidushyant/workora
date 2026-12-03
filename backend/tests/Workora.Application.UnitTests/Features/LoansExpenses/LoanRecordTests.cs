using FluentAssertions;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.LoansExpenses;

public class LoanRecordTests
{
    [Fact]
    public void Approval_builds_a_month_end_schedule_from_the_month_after_payout()
    {
        var loan = LoanRecord.Create(1, 1, LoanType.PersonalLoan, 10_000m, 3, "Medical", new DateOnly(2026, 1, 10));

        loan.Approve(9, new DateOnly(2026, 1, 20));

        loan.Status.Should().Be(LoanStatus.Active);
        loan.EmiSchedules.Select(e => e.DueDate).Should().Equal(
            new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30));
        loan.EmiSchedules.Select(e => e.EmiAmount).Should().Equal(3_333.33m, 3_333.33m, 3_333.34m);
        loan.EmiSchedules.Sum(e => e.EmiAmount).Should().Be(10_000m);
    }

    [Fact]
    public void Repaying_everything_closes_the_loan_and_reversing_reopens_it()
    {
        var loan = LoanRecord.Create(1, 1, LoanType.SalaryAdvance, 5_000m, 1, "Advance", new DateOnly(2026, 1, 10));
        loan.Approve(9, new DateOnly(2026, 1, 10));

        loan.RecordRepayment(5_000m);
        loan.Status.Should().Be(LoanStatus.Closed);
        loan.RemainingBalance.Should().Be(0m);

        loan.ReverseRepayment(5_000m);
        loan.Status.Should().Be(LoanStatus.Active);
        loan.RemainingBalance.Should().Be(5_000m);
    }
}
