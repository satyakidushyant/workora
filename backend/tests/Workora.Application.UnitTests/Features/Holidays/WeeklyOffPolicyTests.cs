using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Holidays.Handlers;
using Workora.Application.Features.Holidays.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Holidays;

public class WeeklyOffPolicyTests
{
    private const int Company = 3;
    private readonly Mock<IWeeklyOffPolicyRepository> _policies = new();
    private readonly Mock<IGenericRepository<SystemSetting>> _settings = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly List<Branch> _branches;

    public WeeklyOffPolicyTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _branches = new List<Branch> { Branch(1, "Pune"), Branch(2, "Mumbai"), Branch(3, "Delhi") };
        _policies.Setup(p => p.GetBranchesForAssignmentAsync(Company, It.IsAny<CancellationToken>())).ReturnsAsync(() => _branches);
        _policies.Setup(p => p.AddAsync(It.IsAny<WeeklyOffPolicy>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WeeklyOffPolicy p, CancellationToken _) => { Set(p, "Id", 50); return p; });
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

    private static Branch Branch(int id, string name)
    {
        var b = Domain.Entities.Branch.Create(Company, name, name[..3], name);
        Set(b, "Id", id);
        b.Uuid = FakeEntityIdResolver.Uuid(id);
        return b;
    }

    private static Guid[] U(params int[] ids) => ids.Select(FakeEntityIdResolver.Uuid).ToArray();

    private static WeeklyOffPolicy Policy(int id, string name, string days, int company = Company)
    {
        var p = WeeklyOffPolicy.Create(company, name, days);
        Set(p, "Id", id);
        p.Uuid = FakeEntityIdResolver.Uuid(id);
        return p;
    }

    private WeeklyOffPolicyHandlers Handler() => new(_policies.Object, _settings.Object, _unitOfWork.Object, _tenant.Object);

    [Fact]
    public async Task Adding_a_policy_assigns_its_branches()
    {
        var result = await Handler().Handle(new CreateWeeklyOffPolicyCommand(" Six-day week ", new[] { DayOfWeek.Sunday }, true, U(2, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Name.Should().Be("Six-day week");
        result.Data.AlternateSaturdays.Should().BeTrue();
        result.Data.Branches.Select(b => b.Name).Should().Equal("Mumbai", "Pune");
        _branches.Select(b => b.WeeklyOffPolicyId).Should().Equal(50, 50, null);
    }

    [Fact]
    public async Task A_branch_of_another_company_is_refused()
    {
        var result = await Handler().Handle(new CreateWeeklyOffPolicyCommand("Ops", new[] { DayOfWeek.Sunday }, false, U(1, 99)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Field == "BranchIds");
        _policies.Verify(p => p.AddAsync(It.IsAny<WeeklyOffPolicy>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_taken_name_is_refused()
    {
        _policies.Setup(p => p.IsNameTakenAsync(Company, "Ops", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handler().Handle(new CreateWeeklyOffPolicyCommand("Ops", new[] { DayOfWeek.Sunday }, false, Array.Empty<Guid>()), CancellationToken.None);

        result.Errors.Should().Contain(e => e.Field == "Name");
    }

    [Fact]
    public async Task Saving_moves_branches_left_out_back_to_the_company_days()
    {
        var policy = Policy(7, "Ops", "Sunday");
        _policies.Setup(p => p.GetByUuidAsync(policy.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        _branches[0].AssignWeeklyOffPolicy(7);
        _branches[1].AssignWeeklyOffPolicy(7);
        _branches[2].AssignWeeklyOffPolicy(8);

        var result = await Handler().Handle(new UpdateWeeklyOffPolicyCommand(policy.Uuid, "Ops", new[] { DayOfWeek.Saturday, DayOfWeek.Sunday }, false, U(2, 3)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        policy.Days.Should().Be("Saturday,Sunday");
        _branches.Select(b => b.WeeklyOffPolicyId).Should().Equal(null, 7, 7);
    }

    [Fact]
    public async Task Another_companys_policy_is_not_found()
    {
        var theirs = Policy(9, "Theirs", "Sunday", company: 4);
        _policies.Setup(p => p.GetByUuidAsync(theirs.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(theirs);

        (await Handler().Handle(new UpdateWeeklyOffPolicyCommand(theirs.Uuid, "Mine", new[] { DayOfWeek.Sunday }, false, Array.Empty<Guid>()), CancellationToken.None))
            .IsSuccess.Should().BeFalse();
        (await Handler().Handle(new DeleteWeeklyOffPolicyCommand(theirs.Uuid), CancellationToken.None)).IsSuccess.Should().BeFalse();
        _policies.Verify(p => p.Remove(It.IsAny<WeeklyOffPolicy>()), Times.Never);
    }

    [Fact]
    public async Task Removing_a_policy_frees_its_branches()
    {
        var policy = Policy(7, "Ops", "Sunday");
        _policies.Setup(p => p.GetByUuidAsync(policy.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        _branches[0].AssignWeeklyOffPolicy(7);
        _branches[2].AssignWeeklyOffPolicy(8);

        var result = await Handler().Handle(new DeleteWeeklyOffPolicyCommand(policy.Uuid), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _branches.Select(b => b.WeeklyOffPolicyId).Should().Equal(null, null, 8);
        _policies.Verify(p => p.Remove(policy), Times.Once);
    }

    [Fact]
    public async Task A_branch_follows_its_policy_and_others_the_company()
    {
        _settings.Setup(s => s.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<SystemSetting, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SystemSetting.Create(Company, "WeeklyOffPolicy", "Sunday,AlternateSaturday", "Weekly days off"));
        _policies.Setup(p => p.GetForBranchAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Policy(7, "Ops", "Friday"));

        var (branchDays, name) = await WeeklyOffResolver.ResolveAsync(_settings.Object, _policies.Object, Company, 1, CancellationToken.None);
        branchDays.Days.Should().Equal(DayOfWeek.Friday);
        name.Should().Be("Ops");

        var (companyDays, none) = await WeeklyOffResolver.ResolveAsync(_settings.Object, _policies.Object, Company, 2, CancellationToken.None);
        companyDays.Days.Should().Equal(DayOfWeek.Sunday);
        companyDays.AlternateSaturdays.Should().BeTrue();
        none.Should().BeNull();
    }

    [Fact]
    public async Task Another_companys_policy_never_applies()
    {
        _policies.Setup(p => p.GetForBranchAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Policy(7, "Theirs", "Friday", company: 4));

        var (days, name) = await WeeklyOffResolver.ResolveAsync(_settings.Object, _policies.Object, Company, 1, CancellationToken.None);

        days.Days.Should().Equal(DayOfWeek.Sunday);
        name.Should().BeNull();
    }

    [Theory]
    [InlineData("", new[] { DayOfWeek.Sunday }, false, new int[0], "Name")]
    [InlineData("Ops", new DayOfWeek[0], false, new int[0], "Days")]
    [InlineData("Ops", new[] { DayOfWeek.Saturday }, true, new int[0], "AlternateSaturdays")]
    [InlineData("Ops", new[] { DayOfWeek.Sunday, DayOfWeek.Sunday }, false, new int[0], "Days")]
    [InlineData("Ops", new[] { DayOfWeek.Sunday }, false, new[] { 1, 1 }, "BranchIds")]
    public void Checks_the_name_days_and_branches(string name, DayOfWeek[] days, bool alternate, int[] branches, string field)
    {
        new CreateWeeklyOffPolicyCommandValidator().Validate(new CreateWeeklyOffPolicyCommand(name, days, alternate, U(branches)))
            .Errors.Should().Contain(e => e.PropertyName == field);
        new UpdateWeeklyOffPolicyCommandValidator().Validate(new UpdateWeeklyOffPolicyCommand(FakeEntityIdResolver.Uuid(1), name, days, alternate, U(branches)))
            .Errors.Should().Contain(e => e.PropertyName == field);
    }
}
