using System.Globalization;
using Workora.Application.Common.Export;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Common;

/// <summary>Lays each report out as Excel worksheets: a summary first, then one sheet per table.</summary>
public static class ReportSheets
{
    private static string Period(int year, int month) => $"{year}-{month:D2}";

    private static string MonthName(int month) => CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month);

    private static XlsxSheet Summary(ReportScopeDto scope, DateTimeOffset generatedAt, params (string Figure, object? Value)[] figures) =>
        new(ReportColumns.Summary, new[] { ReportColumns.Figure, ReportColumns.Value },
            new List<IReadOnlyList<object?>>
                {
                    new object?[] { ReportColumns.Scope, scope.Label },
                    new object?[] { ReportColumns.Generated, generatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) }
                }
                .Concat(figures.Select(f => (IReadOnlyList<object?>)new[] { f.Figure, f.Value }))
                .ToList());

    private static XlsxSheet Sheet<T>(string name, string[] headers, IEnumerable<T> items, Func<T, object?[]> row) =>
        new(name, headers, items.Select(i => (IReadOnlyList<object?>)row(i)).ToList());

    private static IEnumerable<XlsxSheet> Counts(string name, string label, IReadOnlyList<CountItemDto> items) =>
        items.Count == 0 ? Array.Empty<XlsxSheet>() : new[] { Sheet(name, new[] { label, ReportColumns.Employees }, items, c => new object?[] { c.Label, c.Count }) };

    /// <summary>The headcount report.</summary>
    public static IReadOnlyList<XlsxSheet> Headcount(HeadcountReportDto r, DateTimeOffset generatedAt) =>
        new[]
        {
            Summary(r.Scope, generatedAt, (ReportColumns.Headcount, r.Total), (ReportColumns.Joiners, r.JoinedThisMonth), (ReportColumns.Leavers, r.LeftThisMonth)),
            Sheet(ReportColumns.Trend, new[] { ReportColumns.Month, ReportColumns.Headcount, ReportColumns.Joiners, ReportColumns.Leavers }, r.Trend,
                t => new object?[] { Period(t.Year, t.Month), t.Headcount, t.Joiners, t.Leavers })
        }
        .Concat(Counts(ReportColumns.ByCompany, ReportColumns.Company, r.ByCompany))
        .Concat(Counts(ReportColumns.ByDepartment, ReportColumns.Department, r.ByDepartment))
        .Concat(Counts(ReportColumns.ByBranch, ReportColumns.Branch, r.ByBranch))
        .Concat(Counts(ReportColumns.Status, ReportColumns.Status, r.ByStatus))
        .Concat(Counts(ReportColumns.ByGender, ReportColumns.Gender, r.ByGender))
        .Concat(Counts(ReportColumns.ByEmploymentType, ReportColumns.EmploymentType, r.ByEmploymentType))
        .ToList();

    /// <summary>The attrition report.</summary>
    public static IReadOnlyList<XlsxSheet> Attrition(AttritionReportDto r, DateTimeOffset generatedAt)
    {
        var groupHeaders = new[] { string.Empty, ReportColumns.Opening, ReportColumns.Closing, ReportColumns.Leavers, ReportColumns.AttritionRate };
        IEnumerable<XlsxSheet> Groups(string name, string label, IReadOnlyList<AttritionGroupDto> items) =>
            items.Count == 0 ? Array.Empty<XlsxSheet>() : new[]
            {
                Sheet(name, groupHeaders.Select((h, i) => i == 0 ? label : h).ToArray(), items, g => new object?[] { g.Label, g.Opening, g.Closing, g.Leavers, g.Rate })
            };

        return new[]
        {
            Summary(r.Scope, generatedAt, (ReportColumns.Year, r.Year), (ReportColumns.Opening, r.Opening), (ReportColumns.Joiners, r.Joiners),
                (ReportColumns.Leavers, r.Leavers), (ReportColumns.Voluntary, r.Voluntary), (ReportColumns.Involuntary, r.Involuntary),
                (ReportColumns.Closing, r.Closing), (ReportColumns.AverageHeadcount, r.AverageHeadcount), (ReportColumns.AttritionRate, r.Rate)),
            Sheet(ReportColumns.ByMonth, new[] { ReportColumns.Month, ReportColumns.Opening, ReportColumns.Joiners, ReportColumns.Leavers, ReportColumns.Closing, ReportColumns.AttritionRate },
                r.Months, m => new object?[] { MonthName(m.Month), m.Opening, m.Joiners, m.Leavers, m.Closing, m.Rate })
        }
        .Concat(Groups(ReportColumns.ByCompany, ReportColumns.Company, r.ByCompany))
        .Concat(Groups(ReportColumns.ByDepartment, ReportColumns.Department, r.ByDepartment))
        .Append(Sheet(ReportColumns.Leavers,
            new[] { ReportColumns.Employee, ReportColumns.Code, ReportColumns.Department, ReportColumns.Joined, ReportColumns.Left, ReportColumns.Exit, ReportColumns.TenureMonths, ReportColumns.Reason },
            r.LeaverList, l => new object?[] { l.Name, l.EmployeeCode, l.Department, l.HireDate, l.ExitDate, l.Voluntary ? ReportMessages.Resigned : ReportMessages.Terminated, l.TenureMonths, l.Reason }))
        .ToList();
    }

    /// <summary>The leave report.</summary>
    public static IReadOnlyList<XlsxSheet> Leave(LeaveReportDto r, DateTimeOffset generatedAt)
    {
        IEnumerable<XlsxSheet> Groups(string name, string label, IReadOnlyList<LeaveGroupDto> items) =>
            items.Count == 0 ? Array.Empty<XlsxSheet>() : new[]
            {
                Sheet(name, new[] { label, ReportColumns.Taken, ReportColumns.Pending, ReportColumns.Employees }, items, g => new object?[] { g.Label, g.Taken, g.Pending, g.Employees })
            };

        return new[]
        {
            Summary(r.Scope, generatedAt, (ReportColumns.Year, r.Year), (ReportColumns.Allocated, r.Allocated), (ReportColumns.Taken, r.Taken),
                (ReportColumns.Pending, r.Pending), (ReportColumns.Employees, r.Employees), (ReportColumns.Utilization, r.Rate)),
            Sheet(ReportColumns.ByType, new[] { ReportColumns.LeaveType, ReportColumns.Allocated, ReportColumns.Taken, ReportColumns.Pending, ReportColumns.Employees, ReportColumns.Utilization },
                r.ByType, t => new object?[] { t.LeaveType, t.Allocated, t.Taken, t.Pending, t.Employees, t.Rate })
        }
        .Concat(Groups(ReportColumns.ByCompany, ReportColumns.Company, r.ByCompany))
        .Concat(Groups(ReportColumns.ByDepartment, ReportColumns.Department, r.ByDepartment))
        .Append(Sheet(ReportColumns.ByMonth, new[] { ReportColumns.Month, ReportColumns.Taken }, r.ByMonth, m => new object?[] { MonthName(m.Month), m.Taken }))
        .ToList();
    }

    /// <summary>The attendance report.</summary>
    public static IReadOnlyList<XlsxSheet> Attendance(AttendanceReportDto r, DateTimeOffset generatedAt)
    {
        IEnumerable<XlsxSheet> Groups(string name, string label, IReadOnlyList<AttendanceGroupDto> items) =>
            items.Count == 0 ? Array.Empty<XlsxSheet>() : new[]
            {
                Sheet(name, new[] { label, ReportColumns.Present, ReportColumns.Late, ReportColumns.HalfDay, ReportColumns.Absent, ReportColumns.OnLeave, ReportColumns.AttendanceRate, ReportColumns.LateRate },
                    items, g => new object?[] { g.Label, g.Present, g.Late, g.HalfDay, g.Absent, g.OnLeave, g.Rate, g.LateRate })
            };

        var t = r.Total;
        return new[]
        {
            Summary(r.Scope, generatedAt, (ReportColumns.Month, Period(r.Year, r.Month)), (ReportColumns.Present, t.Present), (ReportColumns.Late, t.Late),
                (ReportColumns.HalfDay, t.HalfDay), (ReportColumns.Absent, t.Absent), (ReportColumns.OnLeave, t.OnLeave),
                (ReportColumns.AttendanceRate, t.Rate), (ReportColumns.LateRate, t.LateRate))
        }
        .Concat(Groups(ReportColumns.ByCompany, ReportColumns.Company, r.ByCompany))
        .Concat(Groups(ReportColumns.ByDepartment, ReportColumns.Department, r.ByDepartment))
        .ToList();
    }

    /// <summary>The payroll cost report.</summary>
    public static IReadOnlyList<XlsxSheet> Payroll(PayrollReportDto r, DateTimeOffset generatedAt)
    {
        IEnumerable<XlsxSheet> Groups(string name, string label, IReadOnlyList<PayrollGroupDto> items) =>
            items.Count == 0 ? Array.Empty<XlsxSheet>() : new[]
            {
                Sheet(name, new[] { label, ReportColumns.Employees, ReportColumns.Gross, ReportColumns.Net, ReportColumns.Share },
                    items, g => new object?[] { g.Label, g.Employees, g.Gross, g.Net, g.Share })
            };

        return new[]
        {
            Summary(r.Scope, generatedAt, (ReportColumns.Months, r.Months), (ReportColumns.Gross, r.Gross), (ReportColumns.Deductions, r.Deductions), (ReportColumns.Net, r.Net)),
            Sheet(ReportColumns.ByMonth, new[] { ReportColumns.Period, ReportColumns.Employees, ReportColumns.Gross, ReportColumns.Deductions, ReportColumns.Net, ReportColumns.AverageGross, ReportColumns.Change },
                r.Periods, p => new object?[] { Period(p.Year, p.Month), p.Employees, p.Gross, p.Deductions, p.Net, p.AverageGross, p.Change })
        }
        .Concat(Groups(ReportColumns.ByCompany, ReportColumns.Company, r.ByCompany))
        .Concat(Groups(ReportColumns.ByDepartment, ReportColumns.Department, r.ByDepartment))
        .ToList();
    }
}
