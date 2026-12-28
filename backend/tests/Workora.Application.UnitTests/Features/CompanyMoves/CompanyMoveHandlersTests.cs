using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.CompanyMoves.Commands;
using Workora.Application.Features.CompanyMoves.Handlers;
using Workora.Application.Features.CompanyMoves.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.CompanyMoves;

public class CompanyMoveHandlersTests
{
    private const int Alpha = 3, Beta = 4, Gamma = 5;
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly MoveDate = new(2026, 7, 1);

    private readonly Mock<ICompanyMoveRepository> _moves = new();
    private readonly Mock<ISalaryStructureRepository> _structures = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUserCompanyAccessRepository> _access = new();
    private readonly Mock<ITenantSnapshotProvider> _snapshots = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly Employee _asha;
    private readonly User _user;
    private readonly List<Employee> _added = new();

    public CompanyMoveHandlersTests()
    {
        _asha = Person(2, Alpha, "Asha", userId: 40);
        _user = (User)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(User));
        Set(_user, "Id", 40);
        Set(_user, "Uuid", Guid.NewGuid());
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Alpha);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Alpha, Beta });
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(((Employee?)null, (string?)null));
        _moves.Setup(r => r.GetEmployeeAsync(_asha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_asha);
        _moves.Setup(r => r.GetCompaniesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => new[] { Company(Beta, "Beta Labs"), Company(Gamma, "Gamma") }
                .Where(c => ids.Contains(c.Id)).ToList());
        _moves.Setup(r => r.GetDepartmentsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => ids.Contains(Beta) ? new List<Department> { Dept(21, Beta) } : new List<Department>());
        _moves.Setup(r => r.GetDesignationsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Designation> { Desig(31, 21) });
        _moves.Setup(r => r.GetBranchesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => ids.Contains(Beta) ? new List<Branch> { Branch(41, Beta) } : new List<Branch>());
        _moves.Setup(r => r.GetCurrentEmployeesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Employee>());
        _moves.Setup(r => r.GetStructuresAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<SalaryStructure>());
        _moves.Setup(r => r.GetLastPaidPeriodsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
        _moves.Setup(r => r.NextEmployeeCodeAsync(Beta, 2026, It.IsAny<CancellationToken>())).ReturnsAsync("EMP-2026-0007");
        _moves.Setup(r => r.AddEmployeeAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
            .Callback<Employee, CancellationToken>((e, _) => { Set(e, "Id", 99); _added.Add(e); }).Returns(Task.CompletedTask);
        _users.Setup(r => r.GetByIdAsync(40, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
        _access.Setup(r => r.GetByUserAsync(40, It.IsAny<CancellationToken>())).ReturnsAsync(new List<UserCompanyAccess> { UserCompanyAccess.Create(40, Alpha, true) });
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private CompanyMoveHandlers Handler() => new(_moves.Object, _structures.Object, _users.Object, _access.Object, _snapshots.Object, _self.Object,
        _tenant.Object, _clock.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver());

    private Task<Workora.Shared.Responses.ApiResponse<Workora.Application.Features.CompanyMoves.DTOs.CompanyMoveResultDto>> Move(int target = Beta,
        int department = 21, DateOnly? date = null) =>
        Handler().Handle(new MoveEmployeeToCompanyCommand(FakeEntityIdResolver.Uuid(_asha.Id), FakeEntityIdResolver.Uuid(target), date ?? MoveDate, FakeEntityIdResolver.Uuid(department),
            FakeEntityIdResolver.Uuid(31), FakeEntityIdResolver.Uuid(41), null, null, null, "Joining the Beta team"), default);

    [Fact]
    public async Task Moving_ends_the_old_record_and_starts_a_linked_one_with_the_same_person_and_sign_in()
    {
        var result = await Move();

        result.IsSuccess.Should().BeTrue();
        result.Data!.EmployeeCode.Should().Be("EMP-2026-0007");
        _asha.EmploymentStatus.Should().Be(EmploymentStatus.Resigned);
        _asha.TerminationDate.Should().Be(MoveDate.AddDays(-1));
        _asha.UserId.Should().BeNull();
        var moved = _added.Single();
        moved.CompanyId.Should().Be(Beta);
        moved.HireDate.Should().Be(MoveDate);
        moved.Email.Should().Be(_asha.Email);
        moved.NationalId.Should().Be(_asha.NationalId);
        moved.Uan.Should().Be("100200300400");
        moved.PreviousEmployeeId.Should().Be(_asha.Id);
        moved.UserId.Should().Be(40);
        _access.Verify(a => a.ReplaceAsync(40, It.Is<IReadOnlyCollection<int>>(c => c.Contains(Alpha) && c.Contains(Beta)), Beta, It.IsAny<CancellationToken>()));
        _snapshots.Verify(s => s.InvalidateUserAccessAsync(_user.Uuid, It.IsAny<CancellationToken>()));
        _moves.Verify(m => m.CopyContactsAsync(_asha, 99, It.IsAny<CancellationToken>()));
        _notifier.Verify(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task An_open_loan_or_assets_out_stop_the_move()
    {
        _moves.Setup(r => r.CountOpenLoansAsync(_asha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        (await Move()).Message.Should().Contain("open loan");

        _moves.Setup(r => r.CountOpenLoansAsync(_asha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _moves.Setup(r => r.CountAssetsOutAsync(_asha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        (await Move()).Message.Should().Contain("2 asset(s)");
        _added.Should().BeEmpty();
        _asha.EmploymentStatus.Should().Be(EmploymentStatus.Active);
    }

    [Fact]
    public async Task Only_companies_the_caller_can_use_and_their_own_departments()
    {
        var other = await Move(Gamma);
        other.Errors!.Single().Field.Should().Be("TargetCompanyId");

        var dept = await Move(department: 99);
        dept.Errors!.Single().Field.Should().Be("DepartmentId");
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task A_date_in_a_paid_month_is_refused()
    {
        _moves.Setup(r => r.GetLastPaidPeriodsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, int> { [Alpha] = 2026 * 12 + 6 });

        var result = await Move();

        result.Errors!.Single().Field.Should().Be("moveDate");
        result.Message.Should().Contain("July 2026");
    }

    [Fact]
    public async Task The_options_list_the_other_companies_and_what_stops_the_move()
    {
        _moves.Setup(r => r.CountDirectReportsAsync(_asha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(3);

        var result = await Handler().Handle(new GetCompanyMoveOptionsQuery(FakeEntityIdResolver.Uuid(_asha.Id)), default);

        result.Data!.Targets.Select(t => t.Name).Should().Equal("Beta Labs");
        result.Data.Targets[0].Departments.Single().Id.Should().Be(FakeEntityIdResolver.Uuid(21));
        result.Data.Targets[0].CompanyId.Should().Be(FakeEntityIdResolver.Uuid(Beta));
        result.Data.Blockers.Should().ContainSingle(b => b.Contains("3 people"));
    }

    [Fact]
    public async Task An_employee_of_another_company_is_not_moved_from_here()
    {
        _tenant.Setup(t => t.CompanyId).Returns(Beta);

        (await Move()).Message.Should().Be(CompanyMoveMessages.NotInActiveCompany);
    }

    private static Employee Person(int id, int company, string first, int? userId = null)
    {
        var e = Employee.Create(company, "E" + id, first, "K", EmailAddress.Create($"{first.ToLowerInvariant()}@example.test"), null, "NID" + id,
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, userId);
        Set(e, "Id", id);
        Set(e, "Company", Company(company, "Alpha Works"));
        e.SetStatutoryIds("ABCDE1234F", "100200300400", null);
        return e;
    }

    private static Company Company(int id, string name)
    {
        var c = (Company)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Company));
        Set(c, "Id", id);
        Set(c, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(c, "Name", name);
        Set(c, "Code", name[..1]);
        return c;
    }

    private static Department Dept(int id, int company)
    {
        var d = (Department)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Department));
        Set(d, "Id", id);
        Set(d, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(d, "CompanyId", company);
        Set(d, "Name", "Engineering");
        return d;
    }

    private static Designation Desig(int id, int department)
    {
        var d = (Designation)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Designation));
        Set(d, "Id", id);
        Set(d, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(d, "DepartmentId", department);
        Set(d, "Title", "Engineer");
        return d;
    }

    private static Branch Branch(int id, int company)
    {
        var b = (Branch)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Branch));
        Set(b, "Id", id);
        Set(b, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(b, "CompanyId", company);
        Set(b, "Name", "Pune");
        return b;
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
