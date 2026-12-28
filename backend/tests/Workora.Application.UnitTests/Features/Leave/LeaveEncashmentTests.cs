using FluentAssertions;
using Workora.Application.Features.Leave.Common;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Handlers;
using Workora.Application.Features.Leave.Queries;
using Workora.Application.Features.Leave.Validators;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Leave;

public class LeaveEncashmentTests
{
    private const int Company = 5;
    private const int Asha = 1;
    private const int Hana = 3;
    private const int Year = 2026;
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 6, 0, 0, TimeSpan.Zero);

    private readonly Mock<ILeaveEncashmentRepository> _encashments = new();
    private readonly Mock<ILeaveRequestRepository> _leave = new();
    private readonly Mock<ILeaveBalanceRepository> _balances = new();
    private readonly Mock<ISalaryStructureRepository> _salaries = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<LeaveEncashment> _standing = new();
    private readonly LeaveType _pl;
    private readonly LeaveBalance _balance;
    private LeaveEncashment? _added;

    public LeaveEncashmentTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _clock.Setup(c => c.UtcNow).Returns(Now);

        _pl = LeaveType.Create(Company, "Privilege Leave", "PL", 18m);
        _pl.Id = 20;
        _pl.SetEncashmentPolicy(true, 10m, 5m);
        _leave.Setup(l => l.GetLeaveTypeByIdAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(_pl);
        _leave.Setup(l => l.GetLeaveTypesAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { _pl });

        _balance = LeaveBalance.Create(Asha, 20, Year, 18m, usedDays: 2m);
        _balances.Setup(b => b.GetBalanceAsync(Asha, 20, Year, It.IsAny<CancellationToken>())).ReturnsAsync(_balance);
        _encashments.Setup(e => e.GetStandingAsync(Asha, Year, It.IsAny<CancellationToken>())).ReturnsAsync(() => _standing.ToList());
        _encashments.Setup(e => e.AddAsync(It.IsAny<LeaveEncashment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LeaveEncashment e, CancellationToken _) => { Dress(e, 9); _added = e; return e; });
        _encashments.Setup(e => e.GetInCompanyAsync(Company, 9, It.IsAny<CancellationToken>())).ReturnsAsync(() => _added);
        As(Asha, hr: false);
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

    private static Employee Person(int id, string first)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "CompanyId", Company);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", $"E{id}");
        Set(e, "EmploymentStatus", EmploymentStatus.Active);
        return e;
    }

    private void Dress(LeaveEncashment e, int id)
    {
        Set(e, "Id", id);
        Set(e, "Employee", Person(e.EmployeeId, "Asha"));
        Set(e, "LeaveType", _pl);
    }

    private void As(int? employeeId, bool hr)
    {
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(((Employee?)(employeeId.HasValue ? Person(employeeId.Value, employeeId == Hana ? "Hana" : "Asha") : null), (string?)null));
        _currentUser.Setup(c => c.HasPermission(It.IsAny<string>())).Returns((string p) => hr && p == "leave.manage");
    }

    private LeaveEncashmentHandlers Handlers() => new(_encashments.Object, _leave.Object, _balances.Object,
        Mock.Of<ILeaveYears>(y => y.ForCompanyAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()) == Task.FromResult(LeaveYear.Calendar)), _salaries.Object, _users.Object,
        _self.Object, _currentUser.Object, _tenant.Object, _clock.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver());

    private LeaveEncashment Pending(decimal days = 4m)
    {
        var e = LeaveEncashment.Ask(Company, Asha, 20, Year, days, "Wedding", Now);
        Dress(e, 9);
        _added = e;
        _balance.ReserveDays(days);
        _standing.Add(e);
        return e;
    }

    [Fact]
    public void A_request_is_decided_once()
    {
        var e = LeaveEncashment.Ask(Company, Asha, 20, Year, 2m, "  ", Now);
        e.Status.Should().Be(LeaveEncashmentStatus.Pending);
        e.Reason.Should().BeNull();
        e.Approve("Hana K", " ok ", Now);
        e.Status.Should().Be(LeaveEncashmentStatus.Approved);
        e.DecisionNote.Should().Be("ok");
        e.Invoking(x => x.Reject("Hana K", null, Now)).Should().Throw<DomainException>();
        e.Invoking(x => x.Cancel("Asha K", Now)).Should().Throw<DomainException>();
        e.MarkAsPaid(77, 2000m);
        e.PayrollRunId.Should().Be(77);
        e.UndoPayment();
        e.PaidAmount.Should().BeNull();
    }

    [Fact]
    public void The_policy_and_the_balance_keep_count()
    {
        var t = LeaveType.Create(Company, "Casual", "CL", 12m);
        t.SetEncashmentPolicy(true, 5m, 2m);
        t.EncashMaxDaysPerYear.Should().Be(5m);
        t.SetEncashmentPolicy(false, 5m, 2m);
        (t.IsEncashable, t.EncashMaxDaysPerYear, t.EncashMinBalance).Should().Be((false, 0m, 0m));

        var b = LeaveBalance.Create(Asha, 20, Year, 18m);
        b.ReserveDays(4m);
        b.AvailableDays.Should().Be(14m);
        b.ApplyEncashment(4m);
        (b.UsedDays, b.PendingDays, b.EncashedDays, b.AvailableDays).Should().Be((4m, 0m, 4m, 14m));
    }

    [Fact]
    public void Payroll_pays_a_day_as_a_twenty_sixth_of_basic()
    {
        PayrollAdjustments.EncashmentAmount(26_000m, 2m).Should().Be(2_000m);
        PayrollAdjustments.EncashmentAmount(0m, 2m).Should().Be(0m);

        var outcome = PayrollAdjustments.Apply(26_000m, 1_000m, 25_000m, [], [], null, 26_000m,
            encashments: [new PayrollAdjustments.PayableEncashment(4, 1.5m), new PayrollAdjustments.PayableEncashment(5, 1m)]);
        outcome.EncashmentPay.Should().Be(2_500m);
        outcome.EncashmentAmounts![4].Should().Be(1_500m);
        outcome.Gross.Should().Be(28_500m);
        outcome.Net.Should().Be(27_500m);
        outcome.Lines.Should().ContainSingle(l => l.Code == PayrollAdjustments.EncashmentCode && l.Amount == 2_500m && l.Type == ComponentType.Earning);
    }

    [Fact]
    public async Task Asking_holds_the_days_and_tells_HR()
    {
        var r = await Handlers().Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 4m, "Wedding"), default);
        r.IsSuccess.Should().BeTrue(r.Message);
        r.Data!.Status.Should().Be(LeaveEncashmentStatus.Pending);
        r.Data.CanCancel.Should().BeTrue();
        r.Data.CanApprove.Should().BeFalse();
        _balance.PendingDays.Should().Be(4m);
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Asking_respects_the_yearly_limit_the_balance_to_keep_and_one_pending()
    {
        var h = Handlers();
        // 16 available, keep 5: at most 10 by the yearly limit, 11 by the balance.
        (await h.Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 10.5m, null), default)).Errors!.Single().Field.Should().Be("days");

        _balance.ReserveDays(4m); // 12 available now: keep 5, so 7
        var tooMuch = await h.Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 8m, null), default);
        tooMuch.Message.Should().Contain("must keep 5");
        _balance.ReleaseDays(4m);

        Pending(3m);
        (await h.Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 1m, null), default)).Message.Should().Be(LeaveEncashmentMessages.AlreadyWaitingForThisLeave);

        _pl.SetEncashmentPolicy(false, 0m, 0m);
        (await h.Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 1m, null), default)).Message.Should().Be(LeaveEncashmentMessages.ThisLeaveCannotBeEncashed);

        As(null, hr: true);
        (await h.Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 1m, null), default)).Message.Should().Be(LeaveEncashmentMessages.OnlyEmployeesCanAsk);
    }

    [Fact]
    public async Task Approved_days_count_against_the_yearly_limit()
    {
        var done = Pending(8m);
        done.Approve("Hana K", null, Now);
        _balance.ApplyEncashment(8m);
        var options = (await Handlers().Handle(new GetLeaveEncashmentOptionsQuery(), default)).Data!;
        options.Types.Single().UsedThisYear.Should().Be(8m);
        options.Types.Single().MaxNow.Should().Be(2m);
        (await Handlers().Handle(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 2.5m, null), default)).Message.Should().Contain("at most 2");
    }

    [Fact]
    public async Task HR_approves_and_the_days_become_used()
    {
        Pending(4m);
        As(Hana, hr: true);
        var r = await Handlers().Handle(new ApproveLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), "Enjoy"), default);
        r.IsSuccess.Should().BeTrue(r.Message);
        r.Data!.Status.Should().Be(LeaveEncashmentStatus.Approved);
        r.Data.DecidedByName.Should().Be("Hana K");
        (_balance.UsedDays, _balance.PendingDays, _balance.EncashedDays).Should().Be((6m, 0m, 4m));
        (await Handlers().Handle(new RejectLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), null), default)).Message.Should().Be(LeaveEncashmentMessages.NotWaiting);
    }

    [Fact]
    public async Task Rejecting_or_withdrawing_gives_the_days_back()
    {
        Pending(4m);
        (await Handlers().Handle(new ApproveLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), null), default)).IsSuccess.Should().BeFalse();
        var w = await Handlers().Handle(new CancelLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9)), default);
        w.Data!.Status.Should().Be(LeaveEncashmentStatus.Cancelled);
        _balance.PendingDays.Should().Be(0m);

        _standing.Clear();
        Pending(2m);
        As(Hana, hr: true);
        (await Handlers().Handle(new CancelLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9)), default)).Message.Should().Be(LeaveEncashmentMessages.OnlyTheRequesterCanWithdraw);
        var rej = await Handlers().Handle(new RejectLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), "Not now"), default);
        rej.Data!.Status.Should().Be(LeaveEncashmentStatus.Rejected);
        _balance.PendingDays.Should().Be(0m);
    }

    [Fact]
    public async Task HR_cannot_decide_their_own()
    {
        Pending(4m);
        As(Asha, hr: true);
        (await Handlers().Handle(new ApproveLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), null), default)).Message.Should().Be(LeaveEncashmentMessages.NotYours);
    }

    [Fact]
    public async Task Approval_is_refused_when_the_balance_fell_below_what_must_be_kept()
    {
        Pending(10m); // 6 left, keep 5
        _balance.SetAllocation(14m); // 2 left now
        As(Hana, hr: true);
        var r = await Handlers().Handle(new ApproveLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(9), null), default);
        r.IsSuccess.Should().BeFalse();
        r.Message.Should().Contain("reject this request instead");
    }

    [Fact]
    public void Days_are_whole_or_half()
    {
        var v = new AskLeaveEncashmentCommandValidator();
        v.Validate(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 1.5m, null)).IsValid.Should().BeTrue();
        v.Validate(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 1.25m, null)).IsValid.Should().BeFalse();
        v.Validate(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(20), 0m, null)).IsValid.Should().BeFalse();
        v.Validate(new AskLeaveEncashmentCommand(FakeEntityIdResolver.Uuid(0), 1m, null)).IsValid.Should().BeFalse();
    }
}
