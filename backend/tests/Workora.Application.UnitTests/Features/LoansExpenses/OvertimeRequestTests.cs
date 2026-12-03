using FluentAssertions;
using Workora.Application.Features.Overtime.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.LoansExpenses;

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
        ot.Invoking(o => o.Cancel()).Should().Throw<DomainException>();
        ot.Invoking(o => o.Reject(7, "no")).Should().Throw<DomainException>();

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

        var manager = new OvertimeReviewer(7, IsHr: false, CanApprove: true);
        manager.CanReview(Req(5, 7)).Should().BeTrue();
        manager.CanReview(Req(5, 8)).Should().BeFalse();
        manager.CanSee(Req(5, 8)).Should().BeFalse();

        var hr = new OvertimeReviewer(9, IsHr: true, CanApprove: true);
        hr.CanReview(Req(5, 8)).Should().BeTrue();
        hr.CanReview(Req(9, 7)).Should().BeFalse();

        var noApprove = new OvertimeReviewer(7, IsHr: false, CanApprove: false);
        noApprove.CanReview(Req(5, 7)).Should().BeFalse();
    }
}
