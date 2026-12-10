using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Dashboard.Handlers;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.UnitTests.Features.Dashboard;

/// <summary>The organization dashboard (FR-AC.11).</summary>
public class DashboardOverviewTests
{
    private static CompanyKpiData Kpis(int headcount = 10, int present = 6, int onLeave = 2, int leave = 1, int expenses = 2, int loans = 0, int overtime = 1,
        int corrections = 3, int declarations = 1) =>
        new(headcount, present, onLeave, 2026, 11, PayrollStatus.Approved, leave, expenses, loans, overtime, corrections, declarations, 2, 5);

    [Fact]
    public void Attendance_is_counted_against_those_expected_in()
    {
        Kpis().AttendanceRate.Should().Be(75m, "6 of the 8 not on leave");
        Kpis(headcount: 3, present: 1, onLeave: 0).AttendanceRate.Should().Be(33.3m);
        Kpis(headcount: 2, present: 0, onLeave: 2).AttendanceRate.Should().BeNull("nobody is expected in");
        Kpis(headcount: 0, present: 0, onLeave: 0).AttendanceRate.Should().BeNull();
        Kpis(headcount: 4, present: 5, onLeave: 0).AttendanceRate.Should().Be(100m, "never more than everyone");
    }

    [Fact]
    public void Every_kind_of_request_counts_towards_pending()
    {
        Kpis().PendingTotal.Should().Be(8);
        var dto = GetDashboardOverviewQueryHandler.ToDto("Acme", Kpis());
        dto.Pending.Should().Match<Workora.Application.Features.Dashboard.DTOs.PendingApprovalsDto>(p =>
            p.Leave == 1 && p.Expenses == 2 && p.Overtime == 1 && p.Corrections == 3 && p.Declarations == 1 && p.Total == 8);
        dto.Payroll!.Status.Should().Be(PayrollStatus.Approved);
        dto.OpenJobs.Should().Be(2);
        dto.Openings.Should().Be(5);
    }

    private static (GetDashboardOverviewQueryHandler Handler, Mock<ITenantSubscriptionReader> Plan) Build(bool owner)
    {
        var acme = Company.Create("Acme", "ACME");
        var beta = Company.Create("Beta", "BETA");
        typeof(Company).GetProperty("Id")!.SetValue(acme, 1);
        typeof(Company).GetProperty("Id")!.SetValue(beta, 2);
        var companies = new Mock<ICompanyRepository>();
        companies.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(acme);
        companies.Setup(c => c.GetAllCompaniesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { beta, acme });
        var analytics = new Mock<IAnalyticsRepository>();
        analytics.Setup(a => a.GetCompanyKpisAsync(1, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(Kpis());
        analytics.Setup(a => a.GetCompanyKpisAsync(2, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(Kpis(headcount: 4, present: 4, onLeave: 0));
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(t => t.HasTenant).Returns(true);
        tenant.Setup(t => t.TenantId).Returns(9);
        tenant.Setup(t => t.CompanyId).Returns(1);
        tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 1, 2 });
        var user = new Mock<ICurrentUserService>();
        user.Setup(u => u.IsInRole(RoleNames.TenantAdmin)).Returns(owner);
        var plan = new Mock<ITenantSubscriptionReader>();
        plan.Setup(p => p.ReadAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(new TenantSubscriptionDto { SeatsUsed = 14, SeatLimit = 25, CompaniesUsed = 2, CompanyLimit = 3 });
        var clock = new Mock<IDateTimeProvider>();
        clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 10, 6, 0, 0, TimeSpan.Zero));
        return (new GetDashboardOverviewQueryHandler(analytics.Object, companies.Object, tenant.Object, user.Object, plan.Object, clock.Object), plan);
    }

    [Fact]
    public async Task The_owner_also_sees_every_company_and_the_seats()
    {
        var (handler, _) = Build(owner: true);
        var r = (await handler.Handle(new GetDashboardOverviewQuery(), CancellationToken.None)).Data!;
        r.Company.CompanyName.Should().Be("Acme");
        var org = r.Organization!;
        org.Should().Match<Workora.Application.Features.Dashboard.DTOs.OrganizationSummaryDto>(o =>
            o.SeatsUsed == 14 && o.SeatLimit == 25 && o.CompaniesUsed == 2 && o.CompanyLimit == 3 && o.Headcount == 14 && o.PresentToday == 10 && o.PendingApprovals == 16);
        org.Companies.Select(c => (c.Name, c.IsCurrent)).Should().Equal(("Acme", true), ("Beta", false));
    }

    [Fact]
    public async Task Others_see_only_the_active_company()
    {
        var (handler, plan) = Build(owner: false);
        var r = (await handler.Handle(new GetDashboardOverviewQuery(), CancellationToken.None)).Data!;
        r.Organization.Should().BeNull();
        r.Company.Headcount.Should().Be(10);
        plan.VerifyNoOtherCalls();
    }
}
