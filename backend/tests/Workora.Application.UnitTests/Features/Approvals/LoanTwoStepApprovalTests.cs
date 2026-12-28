using System.Reflection;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;
using Xunit;

namespace Workora.Application.UnitTests.Features.Approvals;

/// <summary>A loan request goes employee, then HR, then finance (FR-25.5).</summary>
public class LoanTwoStepApprovalTests
{
    private const int Owner = 10, Reviewer = 20;
    private static readonly DateOnly Payout = new(2026, 12, 15);
    private readonly Mock<ILoanRepository> _loans = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly LoanRecord _loan;

    public LoanTwoStepApprovalTests()
    {
        var me = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(me, "Id", Reviewer);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((me, (string?)null));
        _loan = LoanRecord.Create(1, Owner, LoanType.SalaryAdvance, 20000, 4, "Medical", new DateOnly(2026, 12, 1));
        _loan.Id = 6;
        _loans.Setup(l => l.GetWithSchedulesAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(_loan);
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private ReviewLoanCommandHandler As(bool hr, bool finance)
    {
        _user.Setup(u => u.HasPermission(PolicyNames.Loans.Review)).Returns(hr);
        _user.Setup(u => u.HasPermission(PolicyNames.Loans.Approve)).Returns(finance);
        return new ReviewLoanCommandHandler(_loans.Object, _self.Object, new Mock<IUnitOfWork>().Object, _user.Object, new FakeEntityIdResolver());
    }

    private Task<ApiResponse<LoanDto>> Forward(ReviewLoanCommandHandler h, string? note = null) => h.Handle(new ForwardLoanCommand(FakeEntityIdResolver.Uuid(6), note), CancellationToken.None);
    private Task<ApiResponse<LoanDto>> Approve(ReviewLoanCommandHandler h) => h.Handle(new ApproveLoanCommand(FakeEntityIdResolver.Uuid(6), Payout), CancellationToken.None);
    private Task<ApiResponse<LoanDto>> Reject(ReviewLoanCommandHandler h) => h.Handle(new RejectLoanCommand(FakeEntityIdResolver.Uuid(6), "Too large"), CancellationToken.None);

    [Fact]
    public async Task Hr_sends_the_request_to_finance_with_a_note()
    {
        var result = await Forward(As(hr: true, finance: false), "  Checked his salary  ");
        result.IsSuccess.Should().BeTrue();
        _loan.Status.Should().Be(LoanStatus.HrReviewed);
        _loan.HrNote.Should().Be("Checked his salary");
        _loan.HrReviewedAt.Should().NotBeNull();
        _loan.IsAwaitingDecision.Should().BeTrue();
    }

    [Fact]
    public async Task Finance_cannot_approve_before_hr_has_checked_it()
    {
        var result = await Approve(As(hr: false, finance: true));
        result.Message.Should().Be(LoanMessages.WaitingForHrFirst);
        _loan.Status.Should().Be(LoanStatus.PendingApproval);
    }

    [Fact]
    public async Task Finance_approves_what_hr_sent_on()
    {
        _loan.SendToFinance(3, null);
        (await Approve(As(hr: false, finance: true))).IsSuccess.Should().BeTrue();
        _loan.Status.Should().Be(LoanStatus.Active);
        _loan.EmiSchedules.Should().HaveCount(4);
    }

    [Fact]
    public async Task Someone_who_does_both_steps_approves_straight_away()
    {
        (await Approve(As(hr: true, finance: true))).IsSuccess.Should().BeTrue();
        _loan.Status.Should().Be(LoanStatus.Active);
        _loan.HrReviewedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Hr_cannot_approve_even_though_the_hr_role_passes_the_endpoint()
    {
        var hr = As(hr: true, finance: false);
        (await Approve(hr)).Message.Should().Be(LoanMessages.OnlyFinanceApproves);
        _loan.SendToFinance(3, null);
        (await Approve(hr)).Message.Should().Be(LoanMessages.OnlyFinanceApproves);
        _loan.Status.Should().Be(LoanStatus.HrReviewed);
    }

    [Fact]
    public async Task Only_hr_sends_a_request_on()
    {
        (await Forward(As(hr: false, finance: true))).Message.Should().Be(LoanMessages.OnlyHrSendsOn);
        _loan.Status.Should().Be(LoanStatus.PendingApproval);
    }

    [Fact]
    public async Task Hr_cannot_send_it_on_twice()
    {
        _loan.SendToFinance(3, null);
        (await Forward(As(hr: true, finance: false))).Message.Should().Be(LoanMessages.NotWaitingForHr);
    }

    [Fact]
    public async Task Hr_rejects_at_its_step_but_not_after_sending_it_on()
    {
        var hr = As(hr: true, finance: false);
        _loan.SendToFinance(3, null);
        (await Reject(hr)).Message.Should().Be(LoanMessages.WaitingForFinance);
        _loan.Status.Should().Be(LoanStatus.HrReviewed);
    }

    [Fact]
    public async Task Hr_rejects_a_request_waiting_for_hr()
    {
        (await Reject(As(hr: true, finance: false))).IsSuccess.Should().BeTrue();
        _loan.Status.Should().Be(LoanStatus.Rejected);
    }

    [Fact]
    public async Task Finance_rejects_only_after_hr()
    {
        var finance = As(hr: false, finance: true);
        (await Reject(finance)).Message.Should().Be(LoanMessages.WaitingForHrFirst);
        _loan.SendToFinance(3, null);
        (await Reject(finance)).IsSuccess.Should().BeTrue();
        _loan.Status.Should().Be(LoanStatus.Rejected);
    }

    [Fact]
    public async Task Nobody_reviews_their_own_request()
    {
        var mine = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(mine, "Id", Owner);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((mine, (string?)null));
        (await Forward(As(hr: true, finance: true))).IsSuccess.Should().BeFalse();
        _loan.Status.Should().Be(LoanStatus.PendingApproval);
    }

    [Fact]
    public void The_employee_can_withdraw_while_it_waits_for_finance()
    {
        _loan.SendToFinance(3, null);
        _loan.Withdraw();
        _loan.Status.Should().Be(LoanStatus.Withdrawn);
    }
}
