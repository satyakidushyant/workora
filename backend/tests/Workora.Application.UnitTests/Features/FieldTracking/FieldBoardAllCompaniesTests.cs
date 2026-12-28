using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.FieldTracking.Handlers;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.FieldTracking;

/// <summary>FR-27.4: the field team board and map across every company the caller may use, each by the same rule.</summary>
public class FieldBoardAllCompaniesTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 6, 0, 0, TimeSpan.Zero);
    private const int Acme = 1;
    private const int Globex = 2;
    private const int Initech = 3;

    private readonly Mock<IFieldVisitRepository> _visits = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IFieldActorResolver> _actors = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<ICompanyRepository> _companies = new();
    private readonly Dictionary<int, FieldActor> _byCompany = new();

    public FieldBoardAllCompaniesTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Acme);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Acme, Globex, Initech });
        _companies.Setup(c => c.GetAllCompaniesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Company(Acme, "Acme"), Company(Globex, "Globex"), Company(Initech, "Initech") });
        _actors.Setup(a => a.ResolveForCompaniesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => ids.Where(_byCompany.ContainsKey).ToDictionary(id => id, id => _byCompany[id]));
        _visits.Setup(v => v.GetVisitsAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FieldVisit>());
        _visits.Setup(v => v.GetPingsAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int companyId, int? _, int? _, DateTimeOffset _, DateTimeOffset _, CancellationToken _) =>
                new List<FieldGpsPing> { Ping(companyId, companyId * 10, $"Person{companyId}") });
    }

    private FieldQueryHandlers Handler() =>
        new(_visits.Object, _employees.Object, Mock.Of<ISelfServiceEmployeeResolver>(), _actors.Object, _tenant.Object, _clock.Object, _companies.Object, new FakeEntityIdResolver());

    [Fact]
    public void Each_company_is_judged_on_its_own()
    {
        var scopes = FieldBoardScope.For(new Dictionary<int, FieldActor>
        {
            [Initech] = new(null, CanManage: false, CanView: true),
            [Globex] = new(70, CanManage: false, CanView: true),
            [Acme] = new(60, CanManage: true, CanView: true)
        });

        scopes.Should().Equal(new FieldBoardScope(Acme, null), new FieldBoardScope(Globex, 70));
        FieldBoardScope.For(new Dictionary<int, FieldActor> { [Acme] = new(60, false, false) }).Should().BeEmpty();
    }

    [Fact]
    public async Task The_all_companies_board_shows_each_company_by_the_same_rule()
    {
        _byCompany[Acme] = new FieldActor(60, CanManage: true, CanView: true);
        _byCompany[Globex] = new FieldActor(70, CanManage: false, CanView: true);
        _byCompany[Initech] = new FieldActor(null, CanManage: false, CanView: true);

        var result = await Handler().Handle(new GetFieldBoardQuery(null, AllCompanies: true), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _visits.Verify(v => v.GetPingsAsync(Acme, null, null, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
        _visits.Verify(v => v.GetPingsAsync(Globex, 70, null, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
        _visits.Verify(v => v.GetPingsAsync(Initech, It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<CancellationToken>()), Times.Never);
        result.Data!.People.Select(p => (p.EmployeeId, p.CompanyName)).Should().BeEquivalentTo(new[] { (FakeEntityIdResolver.Uuid(10), "Acme"), (FakeEntityIdResolver.Uuid(20), "Globex") });
        result.Data.People.Single(p => p.EmployeeId == FakeEntityIdResolver.Uuid(20)).CompanyUuid.Should().NotBeNull();
        result.Data.CanManage.Should().BeTrue();
    }

    [Fact]
    public async Task Only_companies_the_caller_may_use_are_asked_for()
    {
        _byCompany[Acme] = new FieldActor(60, CanManage: true, CanView: true);

        await Handler().Handle(new GetFieldBoardQuery(null, AllCompanies: true), CancellationToken.None);

        _actors.Verify(a => a.ResolveForCompaniesAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { Acme, Globex, Initech })),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Without_the_flag_the_board_is_the_active_company_s_and_names_it()
    {
        _actors.Setup(a => a.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new FieldActor(60, CanManage: false, CanView: true));

        var result = await Handler().Handle(new GetFieldBoardQuery(), CancellationToken.None);

        result.Data!.People.Should().ContainSingle().Which.CompanyName.Should().Be("Acme");
        _visits.Verify(v => v.GetPingsAsync(Acme, 60, null, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
        _actors.Verify(a => a.ResolveForCompaniesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Someone_who_sees_field_work_nowhere_is_refused()
    {
        _byCompany[Acme] = new FieldActor(60, CanManage: false, CanView: false);

        var result = await Handler().Handle(new GetFieldBoardQuery(null, AllCompanies: true), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(FieldTrackingMessages.ActionNotAllowed);
    }

    [Fact]
    public async Task A_person_of_another_allowed_company_opens_when_the_caller_may_see_them_there()
    {
        var report = Person(20, Globex, managerId: 70);
        var stranger = Person(21, Globex, managerId: 71);
        var elsewhere = Person(30, 9, managerId: 70);
        _employees.Setup(e => e.GetByUuidAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new[] { report, stranger, elsewhere }.FirstOrDefault(p => p.Uuid == id));
        _visits.Setup(v => v.GetPingsAsync(Globex, null, It.IsAny<int?>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FieldGpsPing>());
        _byCompany[Globex] = new FieldActor(70, CanManage: false, CanView: true);

        (await Handler().Handle(new GetFieldDayQuery(report.Uuid), CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await Handler().Handle(new GetFieldDayQuery(stranger.Uuid), CancellationToken.None)).Message.Should().Be(FieldTrackingMessages.ActionNotAllowed);
        (await Handler().Handle(new GetFieldDayQuery(elsewhere.Uuid), CancellationToken.None)).Message.Should().Be(FieldTrackingMessages.EmployeeNotFound);
        _actors.Verify(a => a.ResolveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task The_caller_is_a_manager_in_each_company_through_their_record_there()
    {
        var self = new Mock<ISelfServiceEmployeeResolver>();
        self.Setup(s => s.CurrentUserIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(5);
        var left = Person(60, Acme);
        Set(left, "EmploymentStatus", EmploymentStatus.Terminated);
        Set(left, "HireDate", new DateOnly(2025, 1, 1));
        var now = Person(61, Acme);
        Set(now, "HireDate", new DateOnly(2020, 1, 1));
        var employees = new Mock<IEmployeeRepository>();
        employees.Setup(e => e.GetAllByUserIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { left, now, Person(70, Globex) });
        var user = new Mock<ICurrentUserService>();
        user.Setup(u => u.HasPermission(PolicyNames.Field.View)).Returns(true);

        var actors = await new FieldActorResolver(self.Object, user.Object, employees.Object)
            .ResolveForCompaniesAsync(new[] { Acme, Globex, Initech }, CancellationToken.None);

        actors[Acme].Should().Be(new FieldActor(61, false, true));
        actors[Globex].Should().Be(new FieldActor(70, false, true));
        actors[Initech].Should().Be(new FieldActor(null, false, true));
        FieldBoardScope.For(actors).Should().Equal(new FieldBoardScope(Acme, 61), new FieldBoardScope(Globex, 70));
    }

    private static Company Company(int id, string name)
    {
        var c = Workora.Domain.Entities.Company.Create(name, name.ToUpperInvariant());
        c.Id = id;
        return c;
    }

    private static FieldGpsPing Ping(int companyId, int employeeId, string first)
    {
        var ping = FieldGpsPing.Create(companyId, employeeId, 19.07m, 72.87m, Now.AddMinutes(-5), 10, null);
        Set(ping, "Employee", Person(employeeId, companyId, first: first));
        return ping;
    }

    private static Employee Person(int id, int companyId, int? managerId = null, string first = "Asha")
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(e, "CompanyId", companyId);
        Set(e, "ManagerId", managerId);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", "E" + id);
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
