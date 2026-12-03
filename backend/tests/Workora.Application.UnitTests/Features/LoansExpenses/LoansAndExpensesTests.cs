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

public class OvertimeRequestTests
{
    [Fact]
    public void Hours_are_worked_out_from_the_times_and_can_cross_midnight()
    {
        OvertimeRequest.HoursBetween(new TimeOnly(18, 0), new TimeOnly(21, 30)).Should().Be(3.5m);
        OvertimeRequest.HoursBetween(new TimeOnly(22, 0), new TimeOnly(2, 0)).Should().Be(4m);
        OvertimeRequest.HoursBetween(new TimeOnly(9, 0), new TimeOnly(9, 0)).Should().Be(24m);
    }

    [Fact]
    public void Only_pending_overtime_can_be_decided_or_cancelled()
    {
        var ot = OvertimeRequest.Create(1, 5, new DateOnly(2026, 11, 3), new TimeOnly(18, 0), new TimeOnly(20, 0), "Release");
        ot.IsPending.Should().BeTrue();
        ot.HoursRequested.Should().Be(2m);

        ot.Approve(7, null);
        ot.Status.Should().Be(OvertimeRequestStatus.Approved);
        ot.Invoking(o => o.Cancel()).Should().Throw<Workora.Domain.Exceptions.DomainException>();
        ot.Invoking(o => o.Reject(7, "no")).Should().Throw<Workora.Domain.Exceptions.DomainException>();

        ot.MarkAsPaid(3, 500m);
        ot.PaidAmount.Should().Be(500m);
        ot.UndoPayment();
        ot.PayrollRunId.Should().BeNull();
    }

    [Fact]
    public void Reviewers_decide_on_their_reports_or_everyone_as_hr_but_never_their_own()
    {
        OvertimeRequest Req(int employeeId, int? managerId)
        {
            var ot = OvertimeRequest.Create(1, employeeId, new DateOnly(2026, 11, 3), new TimeOnly(18, 0), new TimeOnly(20, 0), "Release");
            var employee = Employee.Create(1, "E" + employeeId, "Asha", "Rao", EmailAddress.Create($"o{employeeId}@example.com"),
                null, "O" + employeeId, new DateOnly(1990, 1, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 1), 1, 1, 1);
            typeof(Employee).GetProperty(nameof(Employee.ManagerId))!.SetValue(employee, managerId);
            typeof(OvertimeRequest).GetProperty(nameof(OvertimeRequest.Employee))!.SetValue(ot, employee);
            return ot;
        }

        var manager = new Workora.Application.Features.Overtime.OvertimeReviewer(7, IsHr: false, CanApprove: true);
        manager.CanReview(Req(5, 7)).Should().BeTrue();
        manager.CanReview(Req(5, 8)).Should().BeFalse();
        manager.CanSee(Req(5, 8)).Should().BeFalse();

        var hr = new Workora.Application.Features.Overtime.OvertimeReviewer(9, IsHr: true, CanApprove: true);
        hr.CanReview(Req(5, 8)).Should().BeTrue();
        hr.CanReview(Req(9, 7)).Should().BeFalse();

        var noApprove = new Workora.Application.Features.Overtime.OvertimeReviewer(7, IsHr: false, CanApprove: false);
        noApprove.CanReview(Req(5, 7)).Should().BeFalse();
    }
}
