using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.OrgChart.Common;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Application.Features.OrgChart.Handlers;
using Workora.Application.Features.OrgChart.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.OrgChart;

public class OrgChartTests
{
    private static readonly OrgChartCompanyRow[] Companies = { new(1, U(1), "Acme"), new(2, U(2), "Beta") };

    private static Guid U(int id) => FakeEntityIdResolver.Uuid(id);

    private static OrgChartPersonRow P(int id, int? manager, int department = 10, int company = 1, string first = "P") =>
        new(id, company, $"E{id}", $"{first}{id}", "K", "Engineer", department, manager, "Pune", U(company), U(department), U(id));

    private static OrgChartDepartmentRow D(int id, int? parent, int? head = null, int company = 1) =>
        new(id, company, $"D{id}", $"Dept{id}", parent, head, U(id), U(company));

    [Fact]
    public void Reporting_lines_have_levels_direct_reports_and_team_sizes()
    {
        // 1 -> 2 -> (3, 4), 4 -> 5; 6 alone
        var chart = OrgChartBuilder.Build(Companies, new[] { P(1, null), P(2, 1), P(3, 2), P(4, 2), P(5, 4), P(6, null) },
            new[] { D(10, null) }, false, false);
        var by = chart.People.ToDictionary(p => p.Id);

        by[U(1)].Should().Match<OrgChartPersonDto>(p => p.ManagerId == null && p.Level == 0 && p.DirectReports == 1 && p.TeamSize == 4);
        by[U(2)].DirectReports.Should().Be(2);
        by[U(2)].TeamSize.Should().Be(3);
        by[U(5)].Level.Should().Be(3);
        by[U(6)].Should().Match<OrgChartPersonDto>(p => p.ManagerId == null && p.TeamSize == 0 && p.Level == 0);
        by[U(3)].FullName.Should().Be("P3 K");
        by[U(3)].DepartmentName.Should().Be("Dept10");
    }

    [Fact]
    public void A_manager_loop_is_broken_so_everyone_is_on_the_chart_once()
    {
        // 1 -> 2 -> 3 -> 1, and 4 reports into the loop
        var chart = OrgChartBuilder.Build(Companies, new[] { P(1, 3), P(2, 1), P(3, 2), P(4, 2) }, Array.Empty<OrgChartDepartmentRow>(), false, false);
        var by = chart.People.ToDictionary(p => p.Id);

        chart.People.Count(p => p.ManagerId == null).Should().Be(1);
        by[U(1)].ManagerId.Should().BeNull("the loop is cut where it closes, at the lowest id");
        by[U(1)].TeamSize.Should().Be(3);
        by[U(3)].ManagerId.Should().Be(U(2));
        by[U(4)].Level.Should().Be(2);
    }

    [Fact]
    public void Managers_who_left_are_outside_or_are_oneself_do_not_count()
    {
        var chart = OrgChartBuilder.Build(Companies, new[] { P(1, 99), P(2, 2), P(3, 4, company: 1), P(4, null, company: 2) },
            Array.Empty<OrgChartDepartmentRow>(), true, true);

        chart.People.Should().OnlyContain(p => p.ManagerId == null);
        chart.People.Should().OnlyContain(p => p.Level == 0);
    }

    [Fact]
    public void Departments_roll_headcount_up_and_show_a_head_only_when_on_the_chart()
    {
        // 10 > 11 > 12; 13 has a parent loop with 14; head 2 of 11 is shown, head 99 of 10 has left
        var people = new[] { P(1, null, 10), P(2, 1, 11), P(3, 2, 12), P(4, 2, 12), P(5, null, 13) };
        var departments = new[] { D(10, null, 99), D(11, 10, 2), D(12, 11), D(13, 14), D(14, 13) };
        var chart = OrgChartBuilder.Build(Companies, people, departments, false, false);
        var by = chart.Departments.ToDictionary(d => d.Id);

        by[U(10)].Should().Match<OrgChartDepartmentDto>(d => d.People == 1 && d.Headcount == 4 && d.HeadEmployeeId == null && d.Level == 0);
        by[U(11)].Should().Match<OrgChartDepartmentDto>(d => d.Headcount == 3 && d.HeadEmployeeId == U(2) && d.HeadName == "P2 K" && d.ParentId == U(10));
        by[U(12)].Should().Match<OrgChartDepartmentDto>(d => d.People == 2 && d.Level == 2);
        by[U(13)].ParentId.Should().BeNull();
        by[U(14)].ParentId.Should().Be(U(13));
        by[U(13)].Headcount.Should().Be(1);
    }

    [Fact]
    public void People_and_departments_come_sorted_by_name()
    {
        var chart = OrgChartBuilder.Build(Companies, new[] { P(2, null, first: "Zoya"), P(1, null, first: "asha") },
            new[] { D(2, null), D(1, null) }, false, false);

        chart.People.Select(p => p.Id).Should().Equal(U(1), U(2));
        chart.Departments.Select(d => d.Id).Should().Equal(U(1), U(2));
        chart.People.Select(p => p.CompanyId).Should().AllBeEquivalentTo(U(1), "only uuids of companies leave the API");
        chart.Companies.Select(c => c.Name).Should().Equal("Acme", "Beta");
    }

    private static (GetOrgChartQueryHandler Handler, Mock<IOrgChartReader> Reader) Handler(bool admin, params int[] allowed)
    {
        var reader = new Mock<IOrgChartReader>();
        reader.Setup(r => r.CompaniesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Companies);
        reader.Setup(r => r.PeopleAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<OrgChartPersonRow>());
        reader.Setup(r => r.DepartmentsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<OrgChartDepartmentRow>());
        var tenant = new Mock<ITenantContext>();
        tenant.SetupGet(t => t.HasTenant).Returns(true);
        tenant.SetupGet(t => t.AllowedCompanyIds).Returns(allowed);
        tenant.SetupGet(t => t.CompanyId).Returns(allowed[0]);
        var user = new Mock<ICurrentUserService>();
        user.Setup(u => u.IsInRole(RoleNames.TenantAdmin)).Returns(admin);
        return (new GetOrgChartQueryHandler(reader.Object, tenant.Object, user.Object), reader);
    }

    [Fact]
    public async Task The_active_company_is_shown_by_default()
    {
        var (handler, reader) = Handler(false, 1, 2);
        var result = await handler.Handle(new GetOrgChartQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.CanSeeAllCompanies.Should().BeFalse();
        reader.Verify(r => r.PeopleAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 1 })), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Only_an_organization_admin_sees_every_company()
    {
        var (refused, _) = Handler(false, 1, 2);
        var no = await refused.Handle(new GetOrgChartQuery(true), CancellationToken.None);
        no.IsSuccess.Should().BeFalse();
        no.Message.Should().Be(OrgChartMessages.AllCompaniesAdminOnly);

        var (handler, reader) = Handler(true, 1, 2);
        var yes = await handler.Handle(new GetOrgChartQuery(true), CancellationToken.None);
        yes.Data!.Should().Match<OrgChartDto>(c => c.AllCompanies && c.CanSeeAllCompanies);
        reader.Verify(r => r.PeopleAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 1, 2 })), It.IsAny<CancellationToken>()));
    }
}
