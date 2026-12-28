using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Exits.Commands;
using Workora.Application.Features.Exits.Handlers;
using Workora.Application.Features.Exits.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Exits;

public class ExitHandlersTests
{
    private const int Company = 3;
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 10);

    private readonly Mock<IEmployeeExitRepository> _exits = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly List<EmployeeExit> _stored = new();
    private readonly List<AssetAssignment> _assetsOut = new();
    private readonly HashSet<string> _permissions = new();
    private readonly Employee _hana = Person(1, first: "Hana");
    private readonly Employee _asha = Person(2, managerId: 4, first: "Asha");
    private Employee? _me;

    public ExitHandlersTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _user.Setup(u => u.HasPermission(It.IsAny<string>())).Returns((string p) => _permissions.Contains(p));
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => (_me, (string?)null));
        _employees.Setup(r => r.GetByUuidAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new[] { _hana, _asha }.FirstOrDefault(e => e.Uuid == id));
        _employees.Setup(r => r.GetWithFullDetailsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new[] { _hana, _asha }.FirstOrDefault(e => e.Id == id));
        _exits.Setup(r => r.AddAsync(It.IsAny<EmployeeExit>(), It.IsAny<CancellationToken>()))
            .Callback<EmployeeExit, CancellationToken>((x, _) =>
            {
                Set(x, "Id", _stored.Count + 1);
                Set(x, "Uuid", FakeEntityIdResolver.Uuid(x.Id));
                Set(x, "Employee", new[] { _hana, _asha }.Single(e => e.Id == x.EmployeeId));
                var n = 0;
                foreach (var i in x.Items)
                {
                    Set(i, "Id", ++n);
                    Set(i, "Uuid", FakeEntityIdResolver.Uuid(n));
                }
                _stored.Add(x);
            })
            .ReturnsAsync((EmployeeExit x, CancellationToken _) => x);
        _exits.Setup(r => r.GetInCompanyAsync(Company, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, int id, CancellationToken _) => _stored.FirstOrDefault(s => s.Id == id));
        _exits.Setup(r => r.GetLatestForEmployeeAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _stored.LastOrDefault(s => s.EmployeeId == id));
        _exits.Setup(r => r.HasOpenAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => _stored.Any(s => s.EmployeeId == id && s.IsOpen));
        _exits.Setup(r => r.GetAssetsOutAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _assetsOut.ToList());
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private ExitHandlers Handler() => new(_exits.Object, _employees.Object, _users.Object, _self.Object, _user.Object, _tenant.Object,
        _clock.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver());

    private void As(Employee? me, params string[] permissions)
    {
        _me = me;
        _permissions.Clear();
        _permissions.UnionWith(permissions);
    }

    private async Task<EmployeeExit> InClearance()
    {
        As(_hana, PolicyNames.Exits.Manage, PolicyNames.Exits.View);
        (await Handler().Handle(new StartExitCommand(_asha.Uuid, ExitType.Resignation, Today, "Moving city"), default)).IsSuccess.Should().BeTrue();
        return _stored.Single();
    }

    [Fact]
    public async Task An_employee_resigns_HR_and_the_manager_are_told_and_it_can_be_withdrawn_until_accepted()
    {
        As(_asha, PolicyNames.Exits.Self);

        var result = await Handler().Handle(new ResignCommand(Today.AddDays(30), "Moving city"), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Exit!.Status.Should().Be(ExitStatus.Submitted);
        result.Data.CanWithdraw.Should().BeTrue();
        result.Data.CanResign.Should().BeFalse();
        _stored.Single().CompanyId.Should().Be(Company);
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.Permission == PolicyNames.Exits.Manage && r.CompanyId == Company),
            It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);

        (await Handler().Handle(new ResignCommand(Today.AddDays(30), "Again"), default)).Message.Should().Contain("already has an exit");
        var withdrawn = await Handler().Handle(new WithdrawMyResignationCommand(), default);
        withdrawn.Data!.Exit!.Status.Should().Be(ExitStatus.Withdrawn);
        withdrawn.Data.CanResign.Should().BeTrue();
    }

    [Fact]
    public async Task A_resignation_cannot_ask_for_a_past_day_nor_be_withdrawn_once_accepted()
    {
        As(_asha, PolicyNames.Exits.Self);
        var past = await Handler().Handle(new ResignCommand(Today.AddDays(-1), "Moving city"), default);
        past.Errors!.Single().Field.Should().Be("lastWorkingDay");

        await Handler().Handle(new ResignCommand(Today.AddDays(30), "Moving city"), default);
        As(_hana, PolicyNames.Exits.Manage);
        var accepted = await Handler().Handle(new AcceptExitCommand(FakeEntityIdResolver.Uuid(1), Today.AddDays(20), "Agreed"), default);
        accepted.Data!.Status.Should().Be(ExitStatus.InClearance);
        accepted.Data.LastWorkingDay.Should().Be(Today.AddDays(20));
        accepted.Data.RequestedLastDay.Should().Be(Today.AddDays(30));

        As(_asha, PolicyNames.Exits.Self);
        (await Handler().Handle(new WithdrawMyResignationCommand(), default)).Message.Should().Be(ExitMessages.OnlyBeforeAccepted);
    }

    [Fact]
    public async Task Nobody_handles_their_own_exit()
    {
        As(_hana, PolicyNames.Exits.Manage);
        var own = await Handler().Handle(new StartExitCommand(_hana.Uuid, ExitType.Termination, Today, "x"), default);
        own.Message.Should().Be(ExitMessages.NotOwn);

        As(_asha, PolicyNames.Exits.Self);
        await Handler().Handle(new ResignCommand(Today.AddDays(5), "Moving city"), default);
        As(_asha, PolicyNames.Exits.Self, PolicyNames.Exits.Manage);
        (await Handler().Handle(new AcceptExitCommand(FakeEntityIdResolver.Uuid(1), Today.AddDays(5), null), default)).Message.Should().Be(ExitMessages.NotOwn);
    }

    [Fact]
    public async Task Finance_ticks_only_the_settlement_step()
    {
        var exit = await InClearance();
        var settlement = exit.Items.Single(i => i.Area == ExitClearanceArea.Finance);
        var interview = exit.Items.First(i => i.Area == ExitClearanceArea.Hr);
        As(Person(5, first: "Ravi"), PolicyNames.Exits.View, PolicyNames.Payroll.Manage);

        (await Handler().Handle(new MarkExitItemCommand(FakeEntityIdResolver.Uuid(exit.Id), FakeEntityIdResolver.Uuid(interview.Id), true, null), default)).Message.Should().Be(ExitMessages.CannotTick);
        var ticked = await Handler().Handle(new MarkExitItemCommand(FakeEntityIdResolver.Uuid(exit.Id), FakeEntityIdResolver.Uuid(settlement.Id), true, "Paid with June payroll"), default);

        ticked.IsSuccess.Should().BeTrue();
        ticked.Data!.StepsDone.Should().Be(1);
        settlement.IsDone.Should().BeTrue();
        settlement.Note.Should().Be("Paid with June payroll");
    }

    [Fact]
    public async Task Completing_needs_the_clearance_and_the_assets_back_then_the_employee_has_resigned()
    {
        var exit = await InClearance();
        (await Handler().Handle(new CompleteExitCommand(FakeEntityIdResolver.Uuid(exit.Id)), default)).Message.Should().Contain("step(s) open");

        foreach (var i in exit.Items) await Handler().Handle(new MarkExitItemCommand(FakeEntityIdResolver.Uuid(exit.Id), FakeEntityIdResolver.Uuid(i.Id), true, null), default);
        var laptop = (AssetAssignment)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AssetAssignment));
        Set(laptop, "EmployeeId", _asha.Id);
        _assetsOut.Add(laptop);
        (await Handler().Handle(new CompleteExitCommand(FakeEntityIdResolver.Uuid(exit.Id)), default)).Message.Should().Contain("1 asset(s)");

        _assetsOut.Clear();
        var done = await Handler().Handle(new CompleteExitCommand(FakeEntityIdResolver.Uuid(exit.Id)), default);

        done.IsSuccess.Should().BeTrue();
        done.Data!.Status.Should().Be(ExitStatus.Completed);
        _asha.EmploymentStatus.Should().Be(EmploymentStatus.Resigned);
        _asha.TerminationDate.Should().Be(Today);
        _asha.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Another_company_s_exit_is_not_found()
    {
        As(_hana, PolicyNames.Exits.Manage);
        _tenant.Setup(t => t.CompanyId).Returns(8);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 8 });

        (await Handler().Handle(new GetExitQuery(FakeEntityIdResolver.Uuid(1)), default)).Message.Should().Be(ExitMessages.NotFound);
    }

    private static Employee Person(int id, int? managerId = null, string first = "Mira")
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(e, "CompanyId", Company);
        Set(e, "ManagerId", managerId);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", "E" + id);
        Set(e, "HireDate", new DateOnly(2024, 1, 15));
        Set(e, "EmploymentStatus", EmploymentStatus.Active);
        typeof(Employee).GetField("_employmentHistory", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(e, new List<EmployeeEmploymentHistory>());
        return e;
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
        throw new InvalidOperationException(name);
    }
}
