using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.SalaryRevisions.Commands;
using Workora.Application.Features.SalaryRevisions.Handlers;
using Workora.Application.Features.SalaryRevisions.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.SalaryRevisions;

public class SalaryRevisionHandlersTests
{
    private const int Company = 3;
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly July = new(2026, 7, 1);

    private readonly Mock<ISalaryRevisionRepository> _revisions = new();
    private readonly Mock<ISalaryStructureRepository> _structures = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ICurrentUserService> _user = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IPayrollRepository> _payroll = new();
    private readonly List<Payslip> _paid = new();

    private readonly List<SalaryRevision> _stored = new();
    private readonly List<EmployeeSalaryAssignment> _assigned = new();
    private readonly HashSet<string> _permissions = new();
    private readonly SalaryStructure _staff = Structure(11, "Staff");
    private readonly Employee _manager = Person(1);
    private readonly Employee _asha = Person(2, managerId: 1, first: "Asha");
    private readonly Employee _ravi = Person(3, managerId: 9, first: "Ravi");
    private Employee? _me;
    private EmployeeSalaryAssignment _current;

    public SalaryRevisionHandlersTests()
    {
        _me = _manager;
        _current = Salary(_asha.Id, 30_000m);
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _user.Setup(u => u.UserId).Returns(Guid.Parse("00000000-0000-0000-0000-000000000001"));
        _user.Setup(u => u.HasPermission(It.IsAny<string>())).Returns((string p) => _permissions.Contains(p));
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => (_me, (string?)null));
        _employees.Setup(r => r.GetByUuidAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new[] { _manager, _asha, _ravi }.FirstOrDefault(e => e.Uuid == id));
        _structures.Setup(r => r.GetActiveEmployeeAssignmentAsync(It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _current);
        _structures.Setup(r => r.AssignStructureAsync(It.IsAny<EmployeeSalaryAssignment>(), It.IsAny<CancellationToken>()))
            .Callback<EmployeeSalaryAssignment, CancellationToken>((a, _) => _assigned.Add(a)).Returns(Task.CompletedTask);
        _revisions.Setup(r => r.GetEmployeesWithOpenRevisionAsync(Company, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _stored.Where(s => s.IsPending).Select(s => s.EmployeeId).ToHashSet());
        _revisions.Setup(r => r.AddAsync(It.IsAny<SalaryRevision>(), It.IsAny<CancellationToken>()))
            .Callback<SalaryRevision, CancellationToken>((r, _) =>
            {
                Set(r, "Id", _stored.Count + 1);
                Set(r, "Uuid", FakeEntityIdResolver.Uuid(_stored.Count + 1));
                Set(r, "Employee", new[] { _manager, _asha, _ravi }.Single(e => e.Id == r.EmployeeId));
                Set(r, "CurrentStructure", _staff);
                _stored.Add(r);
            })
            .ReturnsAsync((SalaryRevision r, CancellationToken _) => r);
        _revisions.Setup(r => r.GetInCompanyAsync(Company, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, int id, CancellationToken _) => _stored.FirstOrDefault(s => s.Id == id));
        _revisions.Setup(r => r.GetForCompanyAsync(Company, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => _stored.ToList());
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _payroll.Setup(p => p.GetEmployeePayslipsForPeriodAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int employeeId, int from, int _, CancellationToken _) =>
                _paid.Where(p => p.EmployeeId == employeeId && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= from).ToList());
    }

    private SalaryRevisionHandlers Handler() => new(_revisions.Object, _structures.Object, _employees.Object, _users.Object, _self.Object,
        _user.Object, _tenant.Object, _clock.Object, _notifier.Object, _unitOfWork.Object, _payroll.Object, new FakeEntityIdResolver());

    private void As(Employee? me, params string[] permissions)
    {
        _me = me;
        _permissions.Clear();
        _permissions.UnionWith(permissions);
    }

    private Task<Workora.Shared.Responses.ApiResponse<Workora.Application.Features.SalaryRevisions.DTOs.SalaryRevisionDto>> Propose(Guid employeeId,
        decimal percent = 10m, DateOnly? from = null) =>
        Handler().Handle(new ProposeSalaryRevisionCommand(employeeId, SalaryRevisionKind.Percentage, percent, from ?? July, "Annual increment"), default);

    [Fact]
    public async Task An_unknown_structure_is_refused_and_the_present_one_is_no_change()
    {
        As(_manager, PolicyNames.Salary.Propose);
        Task<Workora.Shared.Responses.ApiResponse<Workora.Application.Features.SalaryRevisions.DTOs.SalaryRevisionDto>> To(Guid structure) => Handler().Handle(
            new ProposeSalaryRevisionCommand(_asha.Uuid, SalaryRevisionKind.Percentage, 10m, July, "Annual increment", structure), default);

        var unknown = await To(Guid.NewGuid());
        unknown.IsSuccess.Should().BeFalse();
        unknown.Errors!.Single().Field.Should().Be("newStructureId");
        _stored.Should().BeEmpty();

        (await To(FakeEntityIdResolver.Uuid(_staff.Id))).IsSuccess.Should().BeTrue();
        _stored.Single().NewStructureId.Should().BeNull("it is the structure they already have");
    }

    [Fact]
    public async Task A_manager_proposes_for_a_direct_report_and_HR_reviews_it_first()
    {
        As(_manager, PolicyNames.Salary.Propose);

        var result = await Propose(_asha.Uuid);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(SalaryRevisionStatus.PendingHr);
        result.Data.CurrentSalary.Should().Be(30_000m);
        result.Data.NewSalary.Should().Be(33_000m);
        result.Data.CanCancel.Should().BeTrue();
        _stored.Single().CompanyId.Should().Be(Company);
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.Permission == PolicyNames.Salary.Review && r.CompanyId == Company),
            It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_manager_cannot_propose_for_someone_else_s_report_and_nobody_for_themselves()
    {
        As(_manager, PolicyNames.Salary.Propose);
        (await Propose(_ravi.Uuid)).Message.Should().Be(SalaryRevisionMessages.NotYourReport);

        As(_asha, PolicyNames.Salary.Propose, PolicyNames.Salary.Review, PolicyNames.Salary.Manage);
        (await Propose(_asha.Uuid)).Message.Should().Be(SalaryRevisionMessages.NotYourOwn);
        _stored.Should().BeEmpty();
    }

    [Fact]
    public async Task HR_proposals_go_straight_to_finance_and_one_revision_is_open_at_a_time()
    {
        As(_manager, PolicyNames.Salary.Propose, PolicyNames.Salary.Review);

        (await Propose(_ravi.Uuid)).Data!.Status.Should().Be(SalaryRevisionStatus.PendingFinance);
        var again = await Propose(_ravi.Uuid);

        again.IsSuccess.Should().BeFalse();
        again.Errors!.Single().Field.Should().Be("employeeId");
    }

    [Fact]
    public async Task A_cut_cannot_start_in_a_paid_month_and_a_raise_reaches_back_a_year_at_most()
    {
        As(_manager, PolicyNames.Salary.Propose);
        _revisions.Setup(r => r.GetLastPaidPeriodAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(2026 * 12 + 5);

        var cut = await Propose(_asha.Uuid, percent: -10m, from: new DateOnly(2026, 6, 1));
        cut.Message.Should().Be(string.Format(SalaryRevisionMessages.PayrollPaidFormat, "June 2026", "1 Jul 2026"));
        cut.Errors!.Single().Field.Should().Be("effectiveFrom");

        var tooEarly = await Propose(_asha.Uuid, from: new DateOnly(2025, 5, 31));
        tooEarly.Message.Should().Be(string.Format(SalaryRevisionMessages.TooFarBackFormat, 12, "1 Jun 2025"));

        (await Propose(_asha.Uuid, from: new DateOnly(2025, 6, 1))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Approving_a_raise_into_paid_months_works_out_the_arrears_of_each()
    {
        _revisions.Setup(r => r.GetLastPaidPeriodAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(2026 * 12 + 5);
        _paid.Add(Slip(_asha.Id, 2026, 5, 31m, PayrollStatus.Disbursed));
        _paid.Add(Slip(_asha.Id, 2026, 6, 15m, PayrollStatus.Approved));
        _paid.Add(Slip(_asha.Id, 2026, 6, 30m, PayrollStatus.Approved, offCycle: true));
        _paid.Add(Slip(_asha.Id, 2026, 4, 30m, PayrollStatus.Approved));
        As(_manager, PolicyNames.Salary.Propose, PolicyNames.Salary.Review);
        var id = (await Propose(_asha.Uuid, from: new DateOnly(2026, 5, 20))).Data!.Id;
        As(_ravi, PolicyNames.Salary.Propose, PolicyNames.Salary.Manage);

        var result = await Handler().Handle(new ApproveSalaryRevisionCommand(id, null), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Arrears.Select(a => (a.Month, a.Amount)).Should().Equal(("May 2026", 3_000m), ("June 2026", 1_500m));
        result.Data.ArrearsTotal.Should().Be(4_500m);
        result.Message.Should().Be(string.Format(SalaryRevisionMessages.ApprovedWithArrearsFormat, "4,500", "May 2026, June 2026"));
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.EmployeeIds!.Contains(_asha.Id)),
            It.Is<NotificationContent>(c => c.Title == NotificationMessages.SalaryArrearsTitle), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Finance_approval_ends_the_old_salary_the_day_before_and_starts_the_new_one()
    {
        As(_manager, PolicyNames.Salary.Propose, PolicyNames.Salary.Review);
        var id = (await Propose(_asha.Uuid)).Data!.Id;
        As(_ravi, PolicyNames.Salary.Propose, PolicyNames.Salary.Manage);

        var result = await Handler().Handle(new ApproveSalaryRevisionCommand(id, null), default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(SalaryRevisionStatus.Approved);
        _current.EffectiveTo.Should().Be(new DateOnly(2026, 6, 30));
        _assigned.Should().ContainSingle().Which.Should().Match<EmployeeSalaryAssignment>(a =>
            a.EmployeeId == _asha.Id && a.SalaryStructureId == _staff.Id && a.BaseSalary == 33_000m && a.EffectiveFrom == July && a.EffectiveTo == null);
    }

    [Fact]
    public async Task Approval_is_refused_when_the_salary_changed_since_and_HR_cannot_approve()
    {
        As(_manager, PolicyNames.Salary.Propose, PolicyNames.Salary.Review);
        var id = (await Propose(_asha.Uuid)).Data!.Id;

        (await Handler().Handle(new ApproveSalaryRevisionCommand(id, null), default)).Message.Should().Be(SalaryRevisionMessages.CannotDecide);

        As(_ravi, PolicyNames.Salary.Propose, PolicyNames.Salary.Manage);
        _current = Salary(_asha.Id, 31_000m);
        (await Handler().Handle(new ApproveSalaryRevisionCommand(id, null), default)).Message.Should().Be(SalaryRevisionMessages.SalaryChanged);
        _assigned.Should().BeEmpty();
    }

    [Fact]
    public async Task A_manager_sees_only_their_reports_revisions()
    {
        As(_manager, PolicyNames.Salary.Propose, PolicyNames.Salary.Review);
        await Propose(_asha.Uuid);
        await Propose(_ravi.Uuid);

        As(_manager, PolicyNames.Salary.Propose);
        _user.Setup(u => u.UserId).Returns(Guid.NewGuid());
        var list = await Handler().Handle(new GetSalaryRevisionsQuery(), default);

        list.Data!.Items.Select(i => i.EmployeeId).Should().Equal(_asha.Uuid);
        list.Data.Items.Single().CanCancel.Should().BeFalse();
    }

    private static Payslip Slip(int employeeId, int year, int month, decimal paidDays, PayrollStatus status, bool offCycle = false)
    {
        var run = (PayrollRun)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(PayrollRun));
        Set(run, "PeriodYear", year);
        Set(run, "PeriodMonth", month);
        Set(run, "Status", status);
        Set(run, "RunType", offCycle ? PayrollRunType.OffCycle : PayrollRunType.Regular);
        var slip = (Payslip)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Payslip));
        Set(slip, "EmployeeId", employeeId);
        Set(slip, "PaidDays", (decimal?)paidDays);
        Set(slip, "PayrollRun", run);
        return slip;
    }

    private EmployeeSalaryAssignment Salary(int employeeId, decimal basic)
    {
        var a = EmployeeSalaryAssignment.Create(employeeId, _staff.Id, basic, new DateOnly(2025, 1, 1));
        Set(a, "SalaryStructure", _staff);
        return a;
    }

    private static SalaryStructure Structure(int id, string name)
    {
        var s = (SalaryStructure)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SalaryStructure));
        Set(s, "Id", id);
        Set(s, "CompanyId", Company);
        Set(s, "Name", name);
        Set(s, "IsActive", true);
        typeof(SalaryStructure).GetField("_components", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(s, new List<SalaryComponent>());
        return s;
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
