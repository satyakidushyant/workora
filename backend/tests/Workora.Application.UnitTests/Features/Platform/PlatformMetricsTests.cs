using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Handlers;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Xunit;

namespace Workora.Application.UnitTests.Features.Platform;

/// <summary>The platform dashboard: organizations, revenue, seats, module usage and delivery health (FR-02.10, FR-AC.11).</summary>
public class PlatformMetricsTests
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly Mock<IPlatformMetricsReader> _reader = new();
    private readonly Mock<IDateTimeProvider> _clock = new();

    public PlatformMetricsTests() => _clock.Setup(c => c.UtcNow).Returns(Now);

    private static PlatformMetricsData Data(PlatformOutboxCounts? outbox = null) => new(
        Tenants: new[]
        {
            new PlatformTenantRow(1, TenantStatus.Active),
            new PlatformTenantRow(2, TenantStatus.Active),
            new PlatformTenantRow(3, TenantStatus.Trial),
            new PlatformTenantRow(4, TenantStatus.Suspended),
            new PlatformTenantRow(5, TenantStatus.Cancelled),
        },
        Subscriptions: new[]
        {
            new PlatformSubscriptionRow(1, SubscriptionStatus.Active, 10, "Starter", 49m, SubscriptionBillingCycle.Monthly, 25),
            new PlatformSubscriptionRow(2, SubscriptionStatus.Active, 20, "Growth", 1200m, SubscriptionBillingCycle.Yearly, 100),
            new PlatformSubscriptionRow(3, SubscriptionStatus.Trial, 10, "Starter", 49m, SubscriptionBillingCycle.Monthly, 25),
            new PlatformSubscriptionRow(4, SubscriptionStatus.Active, 10, "Starter", 49m, SubscriptionBillingCycle.Monthly, 25),
            new PlatformSubscriptionRow(5, SubscriptionStatus.Active, 20, "Growth", 1200m, SubscriptionBillingCycle.Yearly, 100),
        },
        PlanModules: new Dictionary<int, IReadOnlyList<string>> { [10] = new[] { "ATTENDANCE" }, [20] = new[] { "ATTENDANCE", "PAYROLL" } },
        Overrides: new[] { new PlatformOverrideRow(1, "PAYROLL", true), new PlatformOverrideRow(2, "ATTENDANCE", false), new PlatformOverrideRow(5, "ASSETS", true) },
        SeatsUsed: new Dictionary<int, int> { [1] = 20, [2] = 40, [3] = 3, [5] = 90 },
        OrganizationUsers: 12,
        PlatformStaff: 2,
        ActivePlans: 3,
        Outbox: outbox ?? new PlatformOutboxCounts(0, 0, 0, 0, null));

    private async Task<SuperAdminMetricsDto> Run(PlatformMetricsData data)
    {
        _reader.Setup(r => r.ReadAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(data);
        return (await new GetSuperAdminMetricsQueryHandler(_reader.Object, _clock.Object).Handle(new GetSuperAdminMetricsQuery(), CancellationToken.None)).Data!;
    }

    [Fact]
    public async Task Handle_CountsOrganizationsByStatus()
    {
        var m = await Run(Data());

        m.TotalOrganizations.Should().Be(5);
        m.ActiveOrganizations.Should().Be(3);
        m.SuspendedOrganizations.Should().Be(1);
        m.OrganizationsByStatus.Should().Equal(
            new StatusCountDto("Trial", 1), new StatusCountDto("Active", 2), new StatusCountDto("Suspended", 1), new StatusCountDto("Cancelled", 1));
        m.TotalSystemUsers.Should().Be(12);
        m.PlatformStaff.Should().Be(2);
        m.ActiveSubscriptionPlans.Should().Be(3);
    }

    [Fact]
    public async Task Handle_CountsRevenueOfActivePaidSubscriptionsOfLiveOrganizationsOnly()
    {
        var m = await Run(Data());

        // 49 (Starter, org 1) + 1200 / 12 (Growth yearly, org 2) + 49 (Starter, suspended org 4); trial and cancelled excluded.
        m.MonthlyRecurringRevenue.Should().Be(198m);
        m.PayingOrganizations.Should().Be(3);
        m.TrialOrganizations.Should().Be(1);
    }

    [Fact]
    public async Task Handle_CountsSeatsOfLiveOrganizationsOnly()
    {
        var m = await Run(Data());

        m.SeatsSold.Should().Be(25 + 100 + 25 + 25);
        m.SeatsUsed.Should().Be(20 + 40 + 3);
        m.TotalEmployees.Should().Be(63);
    }

    [Fact]
    public async Task Handle_BreaksRevenueAndSeatsDownByPlan()
    {
        var m = await Run(Data());

        m.Plans.Should().Equal(
            new PlanMetricsDto("Growth", 1, 100m, 100, 40),
            new PlanMetricsDto("Starter", 3, 98m, 75, 23));
    }

    [Fact]
    public async Task Handle_CountsModulesWithPlansCoreModulesAndOverrides()
    {
        var m = await Run(Data());
        var usage = m.ModuleUsage.ToDictionary(u => u.ModuleCode, u => u.Organizations);

        usage["EMPLOYEE"].Should().Be(4);
        usage["ATTENDANCE"].Should().Be(3);
        usage["PAYROLL"].Should().Be(2);
        usage["ASSETS"].Should().Be(0);
        m.ModuleUsage.Should().HaveCount(ModuleCodes.All.Count);
        m.ModuleUsage.First().Organizations.Should().Be(4);
    }

    [Fact]
    public async Task Handle_GivenAnEmptyQueue_IsHealthy()
    {
        var m = await Run(Data());

        m.Health.IsHealthy.Should().BeTrue();
        m.Health.OldestPendingEmailMinutes.Should().BeNull();
    }

    [Theory]
    [InlineData(1, 0, 5, false)]
    [InlineData(0, 2, 5, false)]
    [InlineData(0, 0, 30, false)]
    [InlineData(0, 0, 10, true)]
    public async Task Handle_GivenFailuresOrAStuckEmail_IsNotHealthy(int emailsFailed, int smsFailed, int oldestMinutes, bool healthy)
    {
        var m = await Run(Data(new PlatformOutboxCounts(4, emailsFailed, 1, smsFailed, Now.AddMinutes(-oldestMinutes))));

        m.Health.IsHealthy.Should().Be(healthy);
        m.Health.OldestPendingEmailMinutes.Should().Be(oldestMinutes);
        m.Health.EmailsPending.Should().Be(4);
    }
}
