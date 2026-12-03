using FluentAssertions;
using Workora.Application.Features.Expenses;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Xunit;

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
    public void Unadjusted_reverses_apply()
    {
        var outcome = PayrollAdjustments.Apply(50_000m, 5_000m, 45_000m,
            [new PayrollAdjustments.PayableClaim(1, 800m)], [Emi(1, 4, 3_000m)]);

        PayrollAdjustments.Unadjusted(outcome.Gross, outcome.Deductions, outcome.Net, outcome.Reimbursement, outcome.LoanRecovery)
            .Should().Be((50_000m, 5_000m, 45_000m));
    }
}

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

public class ExpenseReviewerTests
{
    private static ExpenseClaim Claim(int employeeId, int? managerId, ExpenseStatus status = ExpenseStatus.Submitted)
    {
        var claim = ExpenseClaim.Create(1, employeeId, ExpenseCategory.Travel, new DateOnly(2026, 1, 5), 500m, null, "Taxi");
        var employee = Employee.Create(1, "E" + employeeId, "Asha", "Rao", EmailAddress.Create($"e{employeeId}@example.com"),
            null, "N" + employeeId, new DateOnly(1990, 1, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 1), 1, 1, 1);
        typeof(Employee).GetProperty(nameof(Employee.Id))!.SetValue(employee, employeeId);
        typeof(Employee).GetProperty(nameof(Employee.ManagerId))!.SetValue(employee, managerId);
        typeof(ExpenseClaim).GetProperty(nameof(ExpenseClaim.Employee))!.SetValue(claim, employee);
        if (status >= ExpenseStatus.ManagerApproved)
        {
            claim.ApproveByManager(1);
        }

        if (status >= ExpenseStatus.FinanceApproved)
        {
            claim.ApproveByFinance(1);
        }

        return claim;
    }

    [Fact]
    public void Nobody_acts_on_their_own_claim()
    {
        var reviewer = new ExpenseReviewer(5, IsFinance: true, CanApprove: true);

        reviewer.ActionsFor(Claim(5, 7)).Should().Be((false, false, false));
        reviewer.CanSee(Claim(5, 7)).Should().BeTrue();
    }

    [Fact]
    public void A_manager_reviews_only_their_reports_submitted_claims()
    {
        var manager = new ExpenseReviewer(7, IsFinance: false, CanApprove: true);

        manager.ActionsFor(Claim(5, 7)).Should().Be((true, false, true));
        manager.ActionsFor(Claim(5, 7, ExpenseStatus.ManagerApproved)).Should().Be((false, false, false));
        manager.CanSee(Claim(5, 8)).Should().BeFalse();
        manager.ActionsFor(Claim(5, 8)).Should().Be((false, false, false));
    }

    [Fact]
    public void Finance_approves_and_can_reject_until_paid()
    {
        var finance = new ExpenseReviewer(9, IsFinance: true, CanApprove: false);

        finance.ActionsFor(Claim(5, 7)).Should().Be((false, true, true));
        finance.ActionsFor(Claim(5, 7, ExpenseStatus.ManagerApproved)).Should().Be((false, true, true));
        finance.ActionsFor(Claim(5, 7, ExpenseStatus.FinanceApproved)).Should().Be((false, false, true));
        finance.CanSee(Claim(5, 8)).Should().BeTrue();
    }
}
