using FluentAssertions;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Errors;

namespace Workora.Application.UnitTests.Common.Tenancy;

public class SubscriptionLifecycleTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private static SubscriptionPlan Plan(int trialDays = 14)
    {
        var plan = SubscriptionPlan.Create("Starter", "Starter plan", 49m, 25, SubscriptionBillingCycle.Monthly, null, 1, trialDays);
        plan.Id = 3;
        return plan;
    }

    [Fact]
    public void Trial_ExpiresTheDayAfterItsEndDate()
    {
        var subscription = TenantSubscription.StartTrial(Plan(14), Today);

        subscription.EndDate.Should().Be(Today.AddDays(14));
        subscription.SeatLimit.Should().Be(25);
        subscription.CompanyLimit.Should().Be(1);
        subscription.Advance(Today.AddDays(14)).Should().Be(SubscriptionTransition.None);
        subscription.Advance(Today.AddDays(15)).Should().Be(SubscriptionTransition.Expire);
        subscription.Status.Should().Be(SubscriptionStatus.Expired);
        subscription.BlocksWrites(Today.AddDays(15)).Should().BeTrue();
    }

    [Fact]
    public void PaidPeriod_GoesPastDueThenSuspendsAfterGrace()
    {
        var subscription = TenantSubscription.StartPaid(Plan(), Today, Today.AddDays(30));

        subscription.Advance(Today.AddDays(31)).Should().Be(SubscriptionTransition.PastDue);
        subscription.Status.Should().Be(SubscriptionStatus.PastDue);
        subscription.GraceUntil.Should().Be(Today.AddDays(30 + TenantSubscription.DefaultGraceDays));
        subscription.BlocksWrites(Today.AddDays(31)).Should().BeFalse();

        subscription.Advance(Today.AddDays(30 + TenantSubscription.DefaultGraceDays)).Should().Be(SubscriptionTransition.None);
        subscription.Advance(Today.AddDays(31 + TenantSubscription.DefaultGraceDays)).Should().Be(SubscriptionTransition.Suspend);
        subscription.BlocksWrites(Today.AddDays(31 + TenantSubscription.DefaultGraceDays)).Should().BeTrue();
    }

    [Fact]
    public void PaidPeriod_NoticedLate_SuspendsAtOnce()
    {
        var subscription = TenantSubscription.StartPaid(Plan(), Today, Today.AddDays(30));

        subscription.Advance(Today.AddDays(60)).Should().Be(SubscriptionTransition.Suspend);
    }

    [Fact]
    public void OpenEndedOrClosedSubscriptions_NeverChange()
    {
        var openEnded = TenantSubscription.StartPaid(Plan(), Today, null);
        openEnded.Advance(Today.AddYears(5)).Should().Be(SubscriptionTransition.None);

        var closed = TenantSubscription.StartTrial(Plan(), Today);
        closed.Close();
        closed.Advance(Today.AddYears(1)).Should().Be(SubscriptionTransition.None);
    }

    [Fact]
    public void MarkPaid_ClearsGraceAndReactivates()
    {
        var subscription = TenantSubscription.StartPaid(Plan(), Today, Today.AddDays(30));
        subscription.Advance(Today.AddDays(31));

        subscription.MarkPaid(Today.AddDays(400));

        subscription.Status.Should().Be(SubscriptionStatus.Active);
        subscription.GraceUntil.Should().BeNull();
        subscription.Advance(Today.AddDays(100)).Should().Be(SubscriptionTransition.None);
    }

    [Fact]
    public void Plan_NormalizesCodeAndDeduplicatesModules()
    {
        var plan = SubscriptionPlan.Create("Growth Plus", "x", 1m, 10, SubscriptionBillingCycle.Monthly);
        plan.Code.Should().Be("GROWTH_PLUS");

        plan.SetModules(new[] { "payroll", "PAYROLL", " leave_mgmt ", "" });
        plan.Modules.Select(m => m.ModuleCode).Should().BeEquivalentTo("PAYROLL", "LEAVE_MGMT");

        plan.SetModules(new[] { "LEAVE_MGMT" });
        plan.Modules.Select(m => m.ModuleCode).Should().BeEquivalentTo("LEAVE_MGMT");
    }

    [Theory]
    [InlineData(2026, 12, 3, 4, 2026, 4, 1, 2027, 3, 31)]
    [InlineData(2027, 2, 10, 4, 2026, 4, 1, 2027, 3, 31)]
    [InlineData(2026, 12, 3, 1, 2026, 1, 1, 2026, 12, 31)]
    public void FinancialYear_ContainsToday(int y, int m, int d, int startMonth, int sy, int sm, int sd, int ey, int em, int ed)
    {
        var (start, end) = CompanyProvisioner.FinancialYearFor(new DateOnly(y, m, d), startMonth);

        start.Should().Be(new DateOnly(sy, sm, sd));
        end.Should().Be(new DateOnly(ey, em, ed));
    }

    [Fact]
    public void TenantInfo_ReadOnlyWhenExpiredOrGraceOver()
    {
        var company = new TenantCompanyInfo(1, Guid.NewGuid(), "A", "A", true);
        TenantInfo Make(TenantStatus status, SubscriptionStatus subStatus, DateOnly? grace) =>
            new(1, Guid.NewGuid(), "T", "T", status, new[] { company })
            {
                Plan = new TenantPlanInfo(3, "STARTER", "Starter", subStatus, Today, Today, grace, 25, 1),
                Modules = new[] { "PAYROLL" }
            };

        Make(TenantStatus.Active, SubscriptionStatus.Active, null).IsReadOnly(Today).Should().BeFalse();
        Make(TenantStatus.Expired, SubscriptionStatus.Expired, null).IsReadOnly(Today).Should().BeTrue();
        Make(TenantStatus.PastDue, SubscriptionStatus.PastDue, Today).IsReadOnly(Today).Should().BeFalse();
        Make(TenantStatus.PastDue, SubscriptionStatus.PastDue, Today.AddDays(-1)).IsReadOnly(Today).Should().BeTrue();

        var tenant = Make(TenantStatus.Active, SubscriptionStatus.Active, null);
        tenant.HasModule("payroll").Should().BeTrue();
        tenant.HasModule("ASSETS").Should().BeFalse();
    }

    [Fact]
    public void SuspendedTenant_OnlyTenantAdminMaySignIn()
    {
        var tenant = new TenantInfo(1, Guid.NewGuid(), "T", "T", TenantStatus.Suspended, Array.Empty<TenantCompanyInfo>());

        var act = () => SessionTenantClaims.EnsureSignInAllowed(tenant);
        act.Should().Throw<TenantAccessException>().Which.ErrorCode.Should().Be(TenancyErrorCodes.TenantSuspended);

        SessionTenantClaims.EnsureSignInAllowed(tenant, isTenantAdmin: true);

        var cancelled = tenant with { Status = TenantStatus.Cancelled };
        var cancelledAdmin = () => SessionTenantClaims.EnsureSignInAllowed(cancelled, isTenantAdmin: true);
        cancelledAdmin.Should().Throw<TenantAccessException>().Which.ErrorCode.Should().Be(TenancyErrorCodes.TenantCancelled);
    }

    [Fact]
    public void User_SecurityVersionRisesOnPasswordChangeAndDeactivation()
    {
        var user = User.Create(EmailAddress.Create("owner@example.test"), "Owner", "One", "hash");
        var start = user.SecurityVersion;

        user.UpdatePassword("hash2");
        user.SecurityVersion.Should().Be(start + 1);

        user.Deactivate();
        user.SecurityVersion.Should().Be(start + 2);
    }
}
