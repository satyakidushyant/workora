using FluentAssertions;
using Workora.Application.Features.Reports.Builder;
using Workora.Application.Features.Reports.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Xunit;
using E = Workora.Application.Features.Reports.Builder.ReportBuilderEngine;

namespace Workora.Application.UnitTests.Features.Reports;

public class ReportBuilderEngineTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly ReportRowContext Ctx = new(id => id == 1 ? "Acme" : "Other", Today, TimeSpan.FromHours(5.5));
    private static readonly ReportDataset Leave = ReportBuilderCatalog.Find("leave")!;
    private static readonly ReportDataset Employees = ReportBuilderCatalog.Find("EMPLOYEES")!;

    private static ReportLeaveRow L(string code, string dept, string type, int day, decimal days, LeaveRequestStatus status = LeaveRequestStatus.Approved) =>
        new(1, code, code, "K", dept, "Pune", type, new DateOnly(2026, 11, day), new DateOnly(2026, 11, day), days, status, DateTimeOffset.UnixEpoch);

    private static readonly object[] LeaveRows =
    {
        L("E1", "Sales", "Casual", 3, 1m), L("E2", "Sales", "Sick", 5, 2m), L("E3", "Ops", "Casual", 4, 0.5m),
        L("E4", "Ops", "Casual", 9, 3m, LeaveRequestStatus.Rejected), L("E5", "", "Casual", 10, 1m)
    };

    private static ReportDefinitionDto Def(params string[] columns) =>
        new("leave", columns, From: new DateOnly(2026, 11, 1), To: new DateOnly(2026, 11, 30));

    private static E.Built Run(ReportDefinitionDto d) => E.Run(E.Normalize(d, Leave), Leave, LeaveRows, Ctx);

    [Fact]
    public void Lays_out_the_chosen_columns_in_order_with_dates_as_text()
    {
        var r = Run(Def("Code", "from", "days", "status", "code"));

        r.Columns.Select(c => c.Key).Should().Equal("code", "from", "days", "status");
        r.Rows[0].Should().Equal("E1", "2026-11-03", 1m, "Approved");
        r.Rows.Should().HaveCount(5);
    }

    [Fact]
    public void Filters_by_text_number_and_date_and_all_must_hold()
    {
        Run(Def("code") with { Filters = new[] { new ReportFilterDto("department", "is", "sales") } }).Rows.Select(r => r[0]).Should().Equal("E1", "E2");
        Run(Def("code") with { Filters = new[] { new ReportFilterDto("leaveType", "contains", "CAS"), new ReportFilterDto("days", "gt", "0.5") } })
            .Rows.Select(r => r[0]).Should().Equal("E1", "E4", "E5");
        Run(Def("code") with { Filters = new[] { new ReportFilterDto("from", "lt", "2026-11-05") } }).Rows.Select(r => r[0]).Should().Equal("E1", "E3");
        Run(Def("code") with { Filters = new[] { new ReportFilterDto("status", "isNot", "Approved") } }).Rows.Select(r => r[0]).Should().Equal("E4");
    }

    [Fact]
    public void Groups_count_rows_and_sum_the_chosen_numbers()
    {
        var r = Run(Def("code", "days") with { GroupBy = "department", SortBy = "days", SortDescending = true });

        r.Columns.Select(c => c.Label).Should().Equal("Department", "Rows", "Total days");
        r.Rows.Should().BeEquivalentTo(new[] { new object?[] { "Ops", 2m, 3.5m }, new object?[] { "Sales", 2m, 3m }, new object?[] { "", 1m, 1m } },
            o => o.WithStrictOrdering());
    }

    [Fact]
    public void Sorts_by_type_with_blanks_last()
    {
        Run(Def("code", "days") with { SortBy = "days" }).Rows.Select(r => r[0]).Should().Equal("E3", "E1", "E5", "E2", "E4");
        Run(Def("code", "days") with { SortBy = "days", SortDescending = true }).Rows.Select(r => r[0]).Should().Equal("E4", "E2", "E1", "E5", "E3");

        var people = new object[]
        {
            new ReportEmployeeRow(1, "A1", "Asha", "K", "Ops", "Dev", "Pune", null, null, Gender.Female, EmploymentType.FullTime, EmploymentStatus.Active,
                new DateOnly(2020, 12, 7), null),
            new ReportEmployeeRow(2, "R1", "Ravi", "K", "Ops", "Dev", "Pune", "Mira", "K", Gender.Male, EmploymentType.FullTime, EmploymentStatus.Resigned,
                new DateOnly(2024, 6, 7), new DateOnly(2025, 6, 7))
        };
        var d = E.Normalize(new ReportDefinitionDto("employees", new[] { "name", "manager", "company", "yearsOfService" }, SortBy: "manager"), Employees);
        E.Run(d, Employees, people, Ctx).Rows.Should().BeEquivalentTo(new[]
        {
            new object?[] { "Ravi K", "Mira K", "Other", 1m },
            new object?[] { "Asha K", null, "Acme", 6m }
        }, o => o.WithStrictOrdering());
    }

    [Fact]
    public void Says_what_is_wrong_with_a_definition()
    {
        string[] Fields(ReportDefinitionDto d, bool payroll = true) =>
            E.Problems(ReportBuilderCatalog.Find(d.Dataset) is { } ds ? E.Normalize(d, ds) : d, payroll).Select(e => $"{e.Field}: {e.Message}").ToArray();

        Fields(new ReportDefinitionDto("salaries", new[] { "code" })).Should().Equal("dataset: Choose what to report on.");
        Fields(new ReportDefinitionDto("payslips", new[] { "code" }, From: Today, To: Today), payroll: false)
            .Should().Equal("dataset: Payslips are shown only to people who can see payroll for the whole company.");
        Fields(new ReportDefinitionDto("overtime", new[] { "code", "paidAmount" }, From: Today, To: Today), payroll: false)
            .Should().Equal("columns: paidAmount is not a column of this report.");
        Fields(new ReportDefinitionDto("leave", Array.Empty<string>())).Should().Equal("columns: Choose at least one column.", "from: Choose the first day.", "to: Choose the last day.");
        Fields(Def("code") with { To = new DateOnly(2027, 12, 1) }).Should().Equal("to: Choose at most 366 days.");
        Fields(Def("code") with { To = new DateOnly(2026, 10, 1) }).Should().Equal("to: The last day cannot be before the first.");
        Fields(Def("code") with
        {
            Filters = new[]
            {
                new ReportFilterDto("days", "contains", "1"), new ReportFilterDto("days", "gt", "many"), new ReportFilterDto("from", "is", "11/03/2026"),
                new ReportFilterDto("salary", "is", "1"), new ReportFilterDto("code", "is", " ")
            }
        }).Should().Equal("filters[0].op: \"contains\" cannot be used with Days.", "filters[1].value: Enter a number.", "filters[2].value: Enter a date.",
            "filters[3].column: salary is not a column of this report.", "filters[4].value: Enter a value.");
        Fields(Def("code") with { GroupBy = "days" }).Should().Equal("groupBy: Group by a column that is not a number.");
        Fields(Def("code") with { GroupBy = "department", SortBy = "code" }).Should().Equal("sortBy: Sort by one of the columns shown.");
        Fields(Def("code") with { GroupBy = "department", SortBy = "rows" }).Should().BeEmpty();
        Fields(new ReportDefinitionDto("employees", new[] { "code" })).Should().BeEmpty();
    }

    [Fact]
    public void Describes_its_filters_for_the_file()
    {
        E.Describe(Def("code") with { Filters = new[] { new ReportFilterDto("department", "is", "Sales"), new ReportFilterDto("days", "gt", "2") } }, Leave)
            .Should().Be("Department is Sales; Days > 2");
        E.Describe(Def("code"), Leave).Should().Be("None");
    }
}
