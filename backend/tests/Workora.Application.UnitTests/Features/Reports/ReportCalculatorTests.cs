using System.IO.Compression;
using FluentAssertions;
using Xunit;
using Workora.Application.Common.Export;
using Workora.Application.Features.Reports.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Reports;

public class ReportCalculatorTests
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly ReportActor Hr = new(1, true, true, true, false);
    private static readonly ReportScope One = new(Hr, new[] { new ReportCompanyEntry(1, "Acme") }, null, "Acme", false);
    private static readonly ReportScope Both = new(Hr, new[] { new ReportCompanyEntry(1, "Acme"), new ReportCompanyEntry(2, "Beta") }, null, "All companies", true);

    private static ReportPersonEntry Person(int id, string hired, EmploymentStatus status = EmploymentStatus.Active, string? left = null,
        string department = "Engineering", int company = 1, Gender gender = Gender.Female, string? reason = null) =>
        new(id, FakeEntityIdResolver.Uuid(id), company, $"P{id}", "K", $"E{id}", department, "Pune", gender, EmploymentType.FullTime, status, DateOnly.Parse(hired),
            left == null ? null : DateOnly.Parse(left), reason, null);

    [Fact]
    public void A_leaver_without_a_termination_date_left_when_their_record_last_changed()
    {
        var p = Person(1, "2024-01-01", EmploymentStatus.Resigned) with { UpdatedAt = new DateTimeOffset(2026, 3, 9, 20, 0, 0, TimeSpan.Zero) };
        ReportCalculator.ExitDate(p, Ist).Should().Be(new DateOnly(2026, 3, 10), "20:00 UTC is the next day in India");
        ReportCalculator.ExitDate(Person(2, "2024-01-01"), Ist).Should().BeNull();
    }

    [Fact]
    public void Headcount_counts_people_in_place_today_and_the_months_joiners_and_leavers()
    {
        var people = new[]
        {
            Person(1, "2024-01-01"),
            Person(2, "2026-12-01", department: "Sales", gender: Gender.Male),
            Person(3, "2025-05-01", EmploymentStatus.Terminated, "2026-12-02"),
            Person(4, "2026-12-20"),                                    // joins later this month
            Person(5, "2025-01-01", EmploymentStatus.Resigned, "2026-12-31") // serving notice
        };

        var r = ReportCalculator.Headcount(One, people, Today, Ist);

        r.Total.Should().Be(3);
        r.JoinedThisMonth.Should().Be(1);
        r.LeftThisMonth.Should().Be(1);
        r.ByDepartment.Should().ContainEquivalentOf(new { Label = "Engineering", Count = 2 });
        r.ByGender.Should().ContainEquivalentOf(new { Label = "Male", Count = 1 });
        r.ByCompany.Should().BeEmpty();
        r.Trend.Should().HaveCount(12);
        r.Trend[^1].Should().BeEquivalentTo(new { Year = 2026, Month = 12, Headcount = 3 });
        r.Trend[^2].Should().BeEquivalentTo(new { Year = 2026, Month = 11, Headcount = 3, Joiners = 0, Leavers = 0 });
        r.Trend[0].Should().BeEquivalentTo(new { Year = 2026, Month = 1, Headcount = 3 });
    }

    [Fact]
    public void Attrition_is_leavers_over_average_headcount()
    {
        var people = new List<ReportPersonEntry>();
        for (var i = 1; i <= 10; i++) people.Add(Person(i, "2024-01-01"));
        people.Add(Person(11, "2024-01-01", EmploymentStatus.Resigned, "2026-03-15", reason: "Moved city"));
        people.Add(Person(12, "2024-06-10", EmploymentStatus.Terminated, "2026-07-01", department: "Sales"));
        people.Add(Person(13, "2026-02-01"));
        people.Add(Person(14, "2023-01-01", EmploymentStatus.Resigned, "2025-06-30")); // left the year before

        var r = ReportCalculator.Attrition(One, people, 2026, Today, Ist, showReasons: true);

        r.Opening.Should().Be(12);
        r.Joiners.Should().Be(1);
        r.Leavers.Should().Be(2);
        r.Voluntary.Should().Be(1);
        r.Involuntary.Should().Be(1);
        r.Closing.Should().Be(11);
        r.AverageHeadcount.Should().Be(11.5m);
        r.Rate.Should().Be(17.4m);
        r.Months.Should().HaveCount(12);
        r.Months[2].Should().BeEquivalentTo(new { Month = 3, Opening = 13, Leavers = 1, Closing = 12 });
        r.ByDepartment.Should().ContainEquivalentOf(new { Label = "Sales", Opening = 1, Closing = 0, Leavers = 1, Rate = 200m });
        r.LeaverList.Select(l => l.EmployeeId).Should().Equal(FakeEntityIdResolver.Uuid(12), FakeEntityIdResolver.Uuid(11));
        r.LeaverList[1].Should().BeEquivalentTo(new { Voluntary = true, Reason = "Moved city", TenureMonths = 26 });

        ReportCalculator.Attrition(One, people, 2026, Today, Ist, showReasons: false).LeaverList.Should().OnlyContain(l => l.Reason == null);
        ReportCalculator.Attrition(One, people, 2027, Today, Ist, true).Should().BeEquivalentTo(new { Leavers = 0, Joiners = 0, Rate = 0m });
        ReportCalculator.Attrition(One, people, 2027, Today, Ist, true).Months.Should().BeEmpty();
    }

    [Fact]
    public void Leave_compares_approved_days_with_days_allocated()
    {
        var requests = new[]
        {
            new ReportLeaveEntry(1, 1, "Engineering", "Casual", new DateOnly(2026, 2, 3), 2, LeaveRequestStatus.Approved),
            new ReportLeaveEntry(1, 1, "Engineering", "Casual", new DateOnly(2026, 5, 3), 1.5m, LeaveRequestStatus.Approved),
            new ReportLeaveEntry(2, 2, "Sales", "Casual", new DateOnly(2026, 5, 9), 1, LeaveRequestStatus.PendingManagerApproval),
            new ReportLeaveEntry(2, 2, "Sales", "Sick", new DateOnly(2026, 6, 1), 3, LeaveRequestStatus.Rejected),
            new ReportLeaveEntry(3, 2, "Sales", "Sick", new DateOnly(2026, 6, 1), 1, LeaveRequestStatus.Approved)
        };
        var allocations = new[]
        {
            new ReportLeaveAllocationEntry(1, "Casual", 10), new ReportLeaveAllocationEntry(2, "casual", 10), new ReportLeaveAllocationEntry(2, "Earned", 15)
        };

        var r = ReportCalculator.Leave(Both, requests, allocations, 2026);

        r.Allocated.Should().Be(35);
        r.Taken.Should().Be(4.5m);
        r.Pending.Should().Be(1);
        r.Employees.Should().Be(2);
        r.Rate.Should().Be(12.9m);
        r.ByType.Should().ContainEquivalentOf(new { LeaveType = "Casual", Allocated = 20m, Taken = 3.5m, Pending = 1m, Employees = 1, Rate = (decimal?)17.5m });
        r.ByType.Should().ContainEquivalentOf(new { LeaveType = "Sick", Allocated = 0m, Taken = 1m, Rate = (decimal?)null });
        r.ByType.Should().ContainEquivalentOf(new { LeaveType = "Earned", Taken = 0m, Rate = (decimal?)0m });
        r.ByCompany.Select(c => c.Label).Should().BeEquivalentTo("Acme", "Beta");
        r.ByMonth.Should().HaveCount(12);
        r.ByMonth[4].Taken.Should().Be(1.5m);
    }

    [Fact]
    public void Attendance_rate_counts_a_half_day_as_half_and_leaves_out_leave_and_holidays()
    {
        var g = ReportCalculator.AttendanceGroup("x", new[]
        {
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.Present, 14),
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.Late, 2),
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.HalfDay, 2),
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.Absent, 2),
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.OnLeave, 3),
            new ReportAttendanceEntry(1, "Eng", AttendanceStatus.Holiday, 1)
        });

        g.Should().BeEquivalentTo(new { Present = 14, Late = 2, HalfDay = 2, Absent = 2, OnLeave = 3, Rate = (decimal?)85m, LateRate = (decimal?)11.1m });
        ReportCalculator.AttendanceGroup("none", Array.Empty<ReportAttendanceEntry>()).Rate.Should().BeNull();
    }

    [Fact]
    public void Payroll_adds_up_months_and_shows_the_change_and_latest_departments()
    {
        var rows = new[]
        {
            new ReportPayrollEntry(1, 2026, 10, "Eng", 2, 200_000, 20_000, 180_000),
            new ReportPayrollEntry(1, 2026, 11, "Eng", 2, 210_000, 21_000, 189_000),
            new ReportPayrollEntry(1, 2026, 11, "Sales", 1, 90_000, 9_000, 81_000)
        };

        var r = ReportCalculator.Payroll(One, rows, 12);

        r.Gross.Should().Be(500_000);
        r.Periods.Should().HaveCount(2);
        r.Periods[0].Change.Should().BeNull();
        r.Periods[1].Should().BeEquivalentTo(new { Employees = 3, Gross = 300_000m, AverageGross = 100_000m, Change = (decimal?)50m });
        (r.LatestYear, r.LatestMonth).Should().Be((2026, 11));
        r.ByDepartment.Should().BeEquivalentTo(new[] { new { Label = "Eng", Share = 70m }, new { Label = "Sales", Share = 30m } }, o => o.WithStrictOrdering());
        ReportCalculator.Payroll(One, Array.Empty<ReportPayrollEntry>(), 12).Should().BeEquivalentTo(new { Gross = 0m, LatestYear = (int?)null });
    }

    [Fact]
    public void Months_between_counts_whole_months()
    {
        ReportCalculator.MonthsBetween(new DateOnly(2024, 1, 15), new DateOnly(2026, 3, 15)).Should().Be(26);
        ReportCalculator.MonthsBetween(new DateOnly(2024, 1, 15), new DateOnly(2026, 3, 14)).Should().Be(25);
        ReportCalculator.MonthsBetween(new DateOnly(2026, 3, 15), new DateOnly(2026, 3, 1)).Should().Be(0);
    }

    [Fact]
    public void The_workbook_is_a_valid_package_with_escaped_text_and_unique_sheet_names()
    {
        var sheets = new[]
        {
            new XlsxSheet("By department", new[] { "Name", "Days" }, new List<IReadOnlyList<object?>> { new object?[] { "R&D <core> =1+1", 2.5m }, new object?[] { null, 3 } }),
            new XlsxSheet("By department", new[] { "A" }, new List<IReadOnlyList<object?>>()),
            new XlsxSheet("A/very:long*sheet?name[that]goes on and on", Array.Empty<string>(), new List<IReadOnlyList<object?>>())
        };

        using var stream = XlsxWriter.Write(sheets);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        zip.Entries.Select(e => e.FullName).Should().Contain(new[] { "[Content_Types].xml", "xl/workbook.xml", "xl/worksheets/sheet3.xml", "xl/styles.xml" });
        string Read(string path) { using var r = new StreamReader(zip.GetEntry(path)!.Open()); return r.ReadToEnd(); }

        var sheet1 = Read("xl/worksheets/sheet1.xml");
        sheet1.Should().Contain("R&amp;D &lt;core&gt; =1+1").And.Contain("t=\"inlineStr\"").And.Contain("<c r=\"B2\" s=\"2\"><v>2.5</v></c>").And.Contain("<c r=\"B3\"><v>3</v></c>");
        sheet1.Should().NotContain("A3");
        var book = Read("xl/workbook.xml");
        book.Should().Contain("name=\"By department\"").And.Contain("name=\"By department (2)\"").And.Contain("name=\"Averylongsheetnamethatgoes on a\"");
        XlsxWriter.Column(0).Should().Be("A");
        XlsxWriter.Column(25).Should().Be("Z");
        XlsxWriter.Column(26).Should().Be("AA");
        XlsxWriter.Escape("a\u0001b").Should().Be("ab");
    }
}
