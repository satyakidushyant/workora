using FluentAssertions;
using Workora.Application.Features.Expenses.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.LoansExpenses;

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
