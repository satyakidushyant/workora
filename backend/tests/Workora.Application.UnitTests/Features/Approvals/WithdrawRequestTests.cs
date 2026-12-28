using System.Reflection;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Handlers;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Handlers;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Xunit;

namespace Workora.Application.UnitTests.Features.Approvals;

/// <summary>An employee withdraws their own expense claim, loan request or attendance correction while it is pending (FR-APPR.3).</summary>
public class WithdrawRequestTests
{
    private const int Me = 10, Someone = 11;
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IExpenseClaimRepository> _claims = new();
    private readonly Mock<ILoanRepository> _loans = new();
    private readonly Mock<IAttendanceRepository> _attendance = new();

    public WithdrawRequestTests()
    {
        var me = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(me, "Id", Me);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((me, (string?)null));
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private ExpenseClaim Claim(int owner = Me)
    {
        var claim = ExpenseClaim.Create(1, owner, ExpenseCategory.Travel, new DateOnly(2026, 12, 1), 450, "City Cabs", "Client visit");
        claim.Id = 5;
        _claims.Setup(c => c.GetWithEmployeeAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(claim);
        return claim;
    }

    private Task<Workora.Shared.Responses.ApiResponse<Workora.Application.Features.Expenses.DTOs.ExpenseClaimDto>> WithdrawClaim() =>
        new WithdrawExpenseClaimCommandHandler(_claims.Object, _self.Object, _unitOfWork.Object, new FakeEntityIdResolver()).Handle(new WithdrawExpenseClaimCommand(FakeEntityIdResolver.Uuid(5)), CancellationToken.None);

    [Fact]
    public async Task A_pending_claim_is_withdrawn()
    {
        var claim = Claim();

        var result = await WithdrawClaim();

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ExpenseStatus.Withdrawn);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task A_claim_the_manager_approved_can_still_be_withdrawn_until_finance_decides()
    {
        var claim = Claim();
        claim.ApproveByManager(99);

        (await WithdrawClaim()).IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ExpenseStatus.Withdrawn);
    }

    [Fact]
    public async Task A_finance_approved_claim_cannot_be_withdrawn()
    {
        var claim = Claim();
        claim.ApproveByManager(99);
        claim.ApproveByFinance(98);

        (await WithdrawClaim()).IsSuccess.Should().BeFalse();
        claim.Status.Should().Be(ExpenseStatus.FinanceApproved);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Someone_elses_claim_cannot_be_withdrawn()
    {
        var claim = Claim(owner: Someone);

        (await WithdrawClaim()).IsSuccess.Should().BeFalse();
        claim.Status.Should().Be(ExpenseStatus.Submitted);
    }

    [Fact]
    public void A_withdrawn_claim_cannot_be_rejected_afterwards()
    {
        var claim = Claim();
        claim.Withdraw();

        claim.Invoking(c => c.Reject("Late")).Should().Throw<Workora.Domain.Exceptions.DomainException>();
        claim.IsClosedUnpaid.Should().BeTrue();
    }

    private LoanRecord Loan(int owner = Me)
    {
        var loan = LoanRecord.Create(1, owner, LoanType.SalaryAdvance, 20000, 4, "Medical", new DateOnly(2026, 12, 1));
        loan.Id = 6;
        _loans.Setup(l => l.GetWithSchedulesAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(loan);
        return loan;
    }

    private Task<Workora.Shared.Responses.ApiResponse<Workora.Application.Features.Loans.DTOs.LoanDto>> WithdrawLoan() =>
        new WithdrawLoanCommandHandler(_loans.Object, _self.Object, _unitOfWork.Object, new FakeEntityIdResolver()).Handle(new WithdrawLoanCommand(FakeEntityIdResolver.Uuid(6)), CancellationToken.None);

    [Fact]
    public async Task A_pending_loan_request_is_withdrawn()
    {
        var loan = Loan();

        (await WithdrawLoan()).IsSuccess.Should().BeTrue();
        loan.Status.Should().Be(LoanStatus.Withdrawn);
    }

    [Fact]
    public async Task An_approved_loan_cannot_be_withdrawn()
    {
        var loan = Loan();
        loan.Approve(99, new DateOnly(2026, 12, 5));

        (await WithdrawLoan()).IsSuccess.Should().BeFalse();
        loan.Status.Should().Be(LoanStatus.Active);
    }

    [Fact]
    public async Task Someone_elses_loan_cannot_be_withdrawn()
    {
        var loan = Loan(owner: Someone);

        (await WithdrawLoan()).IsSuccess.Should().BeFalse();
        loan.Status.Should().Be(LoanStatus.PendingApproval);
    }

    private AttendanceCorrection Correction(int owner = Me)
    {
        var record = AttendanceRecord.Create(owner, new DateOnly(2026, 12, 1));
        var correction = AttendanceCorrection.Create(1, null, new DateTimeOffset(2026, 12, 1, 18, 0, 0, TimeSpan.FromHours(5.5)), "Forgot to check out");
        Set(correction, "AttendanceRecord", record);
        _attendance.Setup(a => a.GetCorrectionByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(correction);
        return correction;
    }

    private Task<Workora.Shared.Responses.ApiResponse<bool>> WithdrawCorrection() =>
        new WithdrawAttendanceCorrectionCommandHandler(_attendance.Object, _self.Object, _unitOfWork.Object, new FakeEntityIdResolver())
            .Handle(new WithdrawAttendanceCorrectionCommand(FakeEntityIdResolver.Uuid(7)), CancellationToken.None);

    [Fact]
    public async Task An_open_correction_is_withdrawn_even_after_the_manager_approved_it()
    {
        var correction = Correction();
        correction.ApproveByManager(99);

        (await WithdrawCorrection()).IsSuccess.Should().BeTrue();
        correction.Status.Should().Be(CorrectionStatus.Withdrawn);
        correction.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task A_decided_correction_cannot_be_withdrawn()
    {
        var correction = Correction();
        correction.Reject(99, "No proof");

        (await WithdrawCorrection()).IsSuccess.Should().BeFalse();
        correction.Status.Should().Be(CorrectionStatus.Rejected);
    }

    [Fact]
    public async Task Someone_elses_correction_cannot_be_withdrawn()
    {
        var correction = Correction(owner: Someone);

        (await WithdrawCorrection()).IsSuccess.Should().BeFalse();
        correction.Status.Should().Be(CorrectionStatus.Pending);
    }
}
