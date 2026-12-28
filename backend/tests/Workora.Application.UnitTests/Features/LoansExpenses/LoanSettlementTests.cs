using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.Handlers;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.LoansExpenses;

public class LoanSettlementTests
{
    private const int Alpha = 3, Beta = 4;
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 6, 0, 0, TimeSpan.Zero);

    private readonly Mock<ILoanRepository> _loans = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly LoanRecord _loan;

    public LoanSettlementTests()
    {
        _loan = Active(12_000m, 4);
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _user.Setup(u => u.HasPermission(Workora.Shared.Constants.Authorization.PolicyNames.Loans.Approve)).Returns(true);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Alpha);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Alpha, Beta });
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(((Employee?)null, (string?)null));
        _self.Setup(s => s.CurrentUserIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(9);
        _loans.Setup(r => r.GetWithSchedulesAsync(70, It.IsAny<CancellationToken>())).ReturnsAsync(_loan);
    }

    private static LoanRecord Active(decimal principal, int months, int companyId = Alpha)
    {
        var loan = LoanRecord.Create(companyId, 2, LoanType.PersonalLoan, principal, months, "Medical", new DateOnly(2026, 1, 10));
        loan.Approve(9, new DateOnly(2026, 1, 15));
        Set(loan, "Id", 70);
        return loan;
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private SettleLoanCommandHandler Handler() =>
        new(_loans.Object, _self.Object, _tenant.Object, _clock.Object, _notifier.Object, _unitOfWork.Object, _user.Object, new FakeEntityIdResolver());

    private static SettleLoanCommand Settle(LoanClosureKind kind = LoanClosureKind.PaidOff, DateOnly? on = null) =>
        new(FakeEntityIdResolver.Uuid(70), kind, on ?? new DateOnly(2026, 6, 5), "Paid by bank transfer");

    [Fact]
    public async Task Only_finance_closes_a_loan_early()
    {
        _user.Setup(u => u.HasPermission(Workora.Shared.Constants.Authorization.PolicyNames.Loans.Approve)).Returns(false);
        var result = await Handler().Handle(Settle(), CancellationToken.None);
        result.Message.Should().Be(Workora.Shared.Constants.Messages.LoanMessages.OnlyFinanceCloses);
        _loan.Status.Should().Be(LoanStatus.Active);
    }

    [Fact]
    public void Settling_closes_the_loan_and_marks_unrecovered_instalments_settled()
    {
        var loan = Active(12_000m, 4);
        var first = loan.EmiSchedules.OrderBy(e => e.InstallmentNumber).First();
        first.MarkAsPaid(5);
        loan.RecordRepayment(first.EmiAmount);

        loan.Settle(LoanClosureKind.PaidOff, new DateOnly(2026, 3, 20), 9, "Paid by cheque");

        loan.Status.Should().Be(LoanStatus.Closed);
        loan.RemainingBalance.Should().Be(0m);
        loan.SettledAmount.Should().Be(9_000m);
        loan.ClosureKind.Should().Be(LoanClosureKind.PaidOff);
        loan.ClosedOn.Should().Be(new DateOnly(2026, 3, 20));
        loan.EmiSchedules.Where(e => !e.IsPaid).Should().OnlyContain(e => e.SettledOn == new DateOnly(2026, 3, 20));
        first.SettledOn.Should().BeNull();
    }

    [Fact]
    public void Cancelling_an_earlier_payroll_after_settling_reopens_only_that_instalment()
    {
        var loan = Active(12_000m, 4);
        var first = loan.EmiSchedules.OrderBy(e => e.InstallmentNumber).First();
        first.MarkAsPaid(5);
        loan.RecordRepayment(first.EmiAmount);
        loan.Settle(LoanClosureKind.WrittenOff, new DateOnly(2026, 3, 20), 9, "Waived");

        first.MarkAsUnpaid();
        loan.ReverseRepayment(first.EmiAmount);

        loan.Status.Should().Be(LoanStatus.Active);
        loan.RemainingBalance.Should().Be(3_000m);
        loan.SettledAmount.Should().Be(9_000m);

        loan.RecordRepayment(3_000m);
        loan.Status.Should().Be(LoanStatus.Closed);
        loan.RemainingBalance.Should().Be(0m);
    }

    [Fact]
    public void Only_an_active_loan_can_be_settled()
    {
        var loan = LoanRecord.Create(Alpha, 2, LoanType.PersonalLoan, 1_000m, 2, "x", new DateOnly(2026, 1, 10));

        var act = () => loan.Settle(LoanClosureKind.PaidOff, new DateOnly(2026, 2, 1), 9, "x");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public async Task Handler_settles_saves_and_tells_the_employee()
    {
        var result = await Handler().Handle(Settle(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be(LoanMessages.PaidOff);
        result.Data!.Status.Should().Be(LoanStatus.Closed);
        result.Data.SettledAmount.Should().Be(12_000m);
        result.Data.NextDueDate.Should().BeNull();
        result.Data.Schedule.Should().OnlyContain(i => i.SettledOn == new DateOnly(2026, 6, 5));
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(),
            It.Is<NotificationContent>(c => c.Message.Contains("12,000.00") && c.Message.Contains("paid off")), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Handler_writes_off_with_its_own_message()
    {
        var result = await Handler().Handle(Settle(LoanClosureKind.WrittenOff), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be(LoanMessages.WrittenOff);
        _loan.ClosureKind.Should().Be(LoanClosureKind.WrittenOff);
    }

    [Fact]
    public async Task Handler_refuses_a_loan_of_another_company()
    {
        _tenant.Setup(t => t.CompanyId).Returns(Beta);

        var result = await Handler().Handle(Settle(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(LoanMessages.NotInThisCompany);
        _loan.Status.Should().Be(LoanStatus.Active);
    }

    [Fact]
    public async Task Handler_refuses_ones_own_loan()
    {
        var me = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(me, "Id", 2);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(((Employee?)me, (string?)null));

        var result = await Handler().Handle(Settle(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(LoanMessages.CannotSettleOwn);
    }

    [Theory]
    [InlineData(2026, 1, 14)]
    [InlineData(2026, 6, 11)]
    public async Task Handler_refuses_a_day_before_payout_or_after_today(int y, int m, int d)
    {
        var result = await Handler().Handle(Settle(on: new DateOnly(y, m, d)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors!.Should().Contain(e => e.Field == "settledOn");
        _loan.Status.Should().Be(LoanStatus.Active);
    }

    [Fact]
    public async Task Handler_refuses_a_closed_loan()
    {
        _loan.Settle(LoanClosureKind.PaidOff, new DateOnly(2026, 2, 1), 9, "x");

        var result = await Handler().Handle(Settle(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(LoanMessages.NotActive);
    }
}
