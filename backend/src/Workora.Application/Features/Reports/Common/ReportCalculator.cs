using Workora.Application.Features.Reports.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Common;

/// <summary>
/// Works out the standard reports from the rows <see cref="IReportRepository"/> reads. Pure: no I/O, no clock.
/// <para>Someone is in the headcount at the end of a day when they joined on or before it and have not left by it.
/// A leaver's exit date is their termination date, or the day their record last changed when none was kept.</para>
/// </summary>
public static class ReportCalculator
{
    /// <summary>The date someone left, or null when they are still employed.</summary>
    public static DateOnly? ExitDate(ReportPersonEntry p, TimeSpan offset)
    {
        if (p.Status is not (EmploymentStatus.Resigned or EmploymentStatus.Terminated)) return null;
        if (p.TerminationDate.HasValue) return p.TerminationDate;
        return p.UpdatedAt.HasValue ? DateOnly.FromDateTime(p.UpdatedAt.Value.ToOffset(offset).DateTime) : p.HireDate;
    }

    /// <summary>Whether someone is in the headcount at the end of <paramref name="day"/>.</summary>
    public static bool InPlace(ReportPersonEntry p, DateOnly? exit, DateOnly day) => p.HireDate <= day && (exit == null || exit > day);

    /// <summary>A part of a whole, in per cent with one decimal; 0 when the whole is 0.</summary>
    public static decimal Percent(decimal part, decimal whole) => whole == 0 ? 0 : Math.Round(part / whole * 100, 1, MidpointRounding.AwayFromZero);

    /// <summary>Whole months from <paramref name="from"/> to <paramref name="to"/>, never below 0.</summary>
    public static int MonthsBetween(DateOnly from, DateOnly to)
    {
        var months = (to.Year - from.Year) * 12 + to.Month - from.Month - (to.Day < from.Day ? 1 : 0);
        return Math.Max(0, months);
    }

    private static DateOnly MonthEnd(int year, int month) => new(year, month, DateTime.DaysInMonth(year, month));

    private static IReadOnlyList<CountItemDto> Counts(IEnumerable<string> labels) =>
        labels.GroupBy(l => l).Select(g => new CountItemDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Count).ThenBy(c => c.Label, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>A gender in words.</summary>
    internal static string Label(Gender gender) => gender switch
    {
        Gender.Male => ReportMessages.Male,
        Gender.Female => ReportMessages.Female,
        Gender.Other => ReportMessages.OtherGender,
        _ => ReportMessages.NotSaid
    };

    /// <summary>An employment type in words.</summary>
    internal static string Label(EmploymentType type) => type switch
    {
        EmploymentType.PartTime => ReportMessages.PartTime,
        EmploymentType.Contract => ReportMessages.Contract,
        EmploymentType.Intern => ReportMessages.Intern,
        _ => ReportMessages.FullTime
    };

    /// <summary>An employment status in words.</summary>
    internal static string Label(EmploymentStatus status) => status switch
    {
        EmploymentStatus.Probation => ReportMessages.Probation,
        EmploymentStatus.OnLeave => ReportMessages.OnLeave,
        EmploymentStatus.Resigned => ReportMessages.Resigned,
        EmploymentStatus.Terminated => ReportMessages.Terminated,
        _ => ReportMessages.Active
    };

    /// <summary>People in place today, by group, and the last <see cref="ReportLimits.TrendMonths"/> months.</summary>
    public static HeadcountReportDto Headcount(ReportScope scope, IReadOnlyList<ReportPersonEntry> people, DateOnly today, TimeSpan offset)
    {
        var rows = people.Select(p => (Person: p, Exit: ExitDate(p, offset))).ToList();
        var current = rows.Where(r => InPlace(r.Person, r.Exit, today)).Select(r => r.Person).ToList();
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var trend = new List<HeadcountMonthDto>();
        for (var i = ReportLimits.TrendMonths - 1; i >= 0; i--)
        {
            var start = monthStart.AddMonths(-i);
            var end = i == 0 ? today : MonthEnd(start.Year, start.Month);
            trend.Add(new HeadcountMonthDto(start.Year, start.Month,
                rows.Count(r => InPlace(r.Person, r.Exit, end)),
                rows.Count(r => r.Person.HireDate >= start && r.Person.HireDate <= end),
                rows.Count(r => r.Exit >= start && r.Exit <= end)));
        }

        return new HeadcountReportDto(scope.ToDto(), today, current.Count,
            trend[^1].Joiners, trend[^1].Leavers,
            Counts(current.Select(p => Label(p.Status))),
            Counts(current.Select(p => p.DepartmentName)),
            Counts(current.Select(p => p.BranchName)),
            Counts(current.Select(p => Label(p.Gender))),
            Counts(current.Select(p => Label(p.EmploymentType))),
            scope.AllCompanies ? Counts(current.Select(p => scope.CompanyName(p.CompanyId))) : Array.Empty<CountItemDto>(),
            trend);
    }

    /// <summary>
    /// Leavers of <paramref name="year"/> against its average headcount, up to today for this year.
    /// <paramref name="showReasons"/> is false in support mode without sensitive-data access.
    /// </summary>
    public static AttritionReportDto Attrition(ReportScope scope, IReadOnlyList<ReportPersonEntry> people, int year, DateOnly today, TimeSpan offset,
        bool showReasons)
    {
        var rows = people.Select(p => (Person: p, Exit: ExitDate(p, offset))).ToList();
        var yearStart = new DateOnly(year, 1, 1);
        var before = yearStart.AddDays(-1);
        var yearEnd = year == today.Year ? today : new DateOnly(year, 12, 31);
        var started = yearStart <= today;

        AttritionGroupDto Group(string label, IReadOnlyCollection<(ReportPersonEntry Person, DateOnly? Exit)> group)
        {
            var opening = group.Count(r => InPlace(r.Person, r.Exit, before));
            var closing = started ? group.Count(r => InPlace(r.Person, r.Exit, yearEnd)) : opening;
            var leavers = started ? group.Count(r => r.Exit >= yearStart && r.Exit <= yearEnd) : 0;
            return new AttritionGroupDto(label, opening, closing, leavers, Percent(leavers, (opening + closing) / 2m));
        }

        var months = new List<AttritionMonthDto>();
        var lastMonth = !started ? 0 : year == today.Year ? today.Month : 12;
        for (var m = 1; m <= lastMonth; m++)
        {
            var start = new DateOnly(year, m, 1);
            var end = year == today.Year && m == today.Month ? today : MonthEnd(year, m);
            var opening = rows.Count(r => InPlace(r.Person, r.Exit, start.AddDays(-1)));
            var closing = rows.Count(r => InPlace(r.Person, r.Exit, end));
            var leavers = rows.Count(r => r.Exit >= start && r.Exit <= end);
            months.Add(new AttritionMonthDto(m, opening, rows.Count(r => r.Person.HireDate >= start && r.Person.HireDate <= end), leavers, closing,
                Percent(leavers, (opening + closing) / 2m)));
        }

        var total = Group(string.Empty, rows);
        var left = started ? rows.Where(r => r.Exit >= yearStart && r.Exit <= yearEnd).ToList() : new();
        var leaverList = left.OrderByDescending(r => r.Exit).ThenBy(r => r.Person.FirstName).Take(ReportLimits.MaxLeaversListed)
            .Select(r => new LeaverDto(r.Person.Uuid, $"{r.Person.FirstName} {r.Person.LastName}".Trim(), r.Person.EmployeeCode, r.Person.DepartmentName,
                r.Person.HireDate, r.Exit!.Value, r.Person.Status == EmploymentStatus.Resigned, showReasons ? r.Person.TerminationReason : null,
                MonthsBetween(r.Person.HireDate, r.Exit.Value)))
            .ToList();

        static List<AttritionGroupDto> Sorted(IEnumerable<AttritionGroupDto> groups) =>
            groups.Where(g => g.Opening + g.Closing + g.Leavers > 0)
                .OrderByDescending(g => g.Leavers).ThenBy(g => g.Label, StringComparer.OrdinalIgnoreCase).ToList();

        return new AttritionReportDto(scope.ToDto(), year, total.Opening,
            started ? rows.Count(r => r.Person.HireDate >= yearStart && r.Person.HireDate <= yearEnd) : 0,
            total.Leavers, left.Count(r => r.Person.Status == EmploymentStatus.Resigned), left.Count(r => r.Person.Status == EmploymentStatus.Terminated),
            total.Closing, Math.Round((total.Opening + total.Closing) / 2m, 1, MidpointRounding.AwayFromZero), total.Rate, months,
            Sorted(rows.GroupBy(r => r.Person.DepartmentName).Select(g => Group(g.Key, g.ToList()))),
            scope.AllCompanies ? Sorted(rows.GroupBy(r => r.Person.CompanyId).Select(g => Group(scope.CompanyName(g.Key), g.ToList()))) : new(),
            leaverList);
    }

    /// <summary>Leave of <paramref name="year"/>: approved days taken, days waiting, and days allocated to people in place.</summary>
    public static LeaveReportDto Leave(ReportScope scope, IReadOnlyList<ReportLeaveEntry> requests, IReadOnlyList<ReportLeaveAllocationEntry> allocations,
        int year)
    {
        static bool Taken(ReportLeaveEntry r) => r.Status == LeaveRequestStatus.Approved;
        static bool Waiting(ReportLeaveEntry r) => r.Status is LeaveRequestStatus.PendingManagerApproval or LeaveRequestStatus.PendingHrApproval;

        LeaveGroupDto Group(string label, IEnumerable<ReportLeaveEntry> group)
        {
            var list = group.ToList();
            return new LeaveGroupDto(label, list.Where(Taken).Sum(r => r.Days), list.Where(Waiting).Sum(r => r.Days),
                list.Where(Taken).Select(r => r.EmployeeId).Distinct().Count());
        }

        var allocated = allocations.GroupBy(a => a.LeaveTypeName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.AllocatedDays), StringComparer.OrdinalIgnoreCase);
        var types = allocated.Keys.Concat(requests.Select(r => r.LeaveTypeName)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name =>
            {
                var g = Group(name, requests.Where(r => string.Equals(r.LeaveTypeName, name, StringComparison.OrdinalIgnoreCase)));
                var days = allocated.GetValueOrDefault(name);
                return new LeaveTypeUsageDto(name, days, g.Taken, g.Pending, g.Employees, days > 0 ? Percent(g.Taken, days) : null);
            })
            .OrderByDescending(t => t.Taken).ThenBy(t => t.LeaveType, StringComparer.OrdinalIgnoreCase).ToList();

        var total = Group(string.Empty, requests);
        var totalAllocated = allocated.Values.Sum();
        static List<LeaveGroupDto> Sorted(IEnumerable<LeaveGroupDto> groups) =>
            groups.OrderByDescending(g => g.Taken).ThenBy(g => g.Label, StringComparer.OrdinalIgnoreCase).ToList();

        return new LeaveReportDto(scope.ToDto(), year, totalAllocated, total.Taken, total.Pending, total.Employees,
            totalAllocated > 0 ? Percent(total.Taken, totalAllocated) : null, types,
            Sorted(requests.GroupBy(r => r.DepartmentName).Select(g => Group(g.Key, g))),
            scope.AllCompanies ? Sorted(requests.GroupBy(r => r.CompanyId).Select(g => Group(scope.CompanyName(g.Key), g))) : new(),
            Enumerable.Range(1, 12).Select(m => new LeaveMonthDto(m, requests.Where(r => Taken(r) && r.StartDate.Month == m).Sum(r => r.Days))).ToList());
    }

    /// <summary>The attendance figures of a group of rows.</summary>
    public static AttendanceGroupDto AttendanceGroup(string label, IEnumerable<ReportAttendanceEntry> rows)
    {
        var list = rows.ToList();
        int Days(AttendanceStatus status) => list.Where(r => r.Status == status).Sum(r => r.Days);
        var present = Days(AttendanceStatus.Present);
        var late = Days(AttendanceStatus.Late);
        var half = Days(AttendanceStatus.HalfDay);
        var absent = Days(AttendanceStatus.Absent);
        var toWork = present + late + half + absent;
        var attended = present + late + half;
        return new AttendanceGroupDto(label, present, late, half, absent, Days(AttendanceStatus.OnLeave),
            toWork > 0 ? Percent(present + late + half / 2m, toWork) : null,
            attended > 0 ? Percent(late, attended) : null);
    }

    /// <summary>Attendance of a month, by department (and company when combined).</summary>
    public static AttendanceReportDto Attendance(ReportScope scope, IReadOnlyList<ReportAttendanceEntry> rows, int year, int month)
    {
        static List<AttendanceGroupDto> Sorted(IEnumerable<AttendanceGroupDto> groups) =>
            groups.OrderBy(g => g.Label, StringComparer.OrdinalIgnoreCase).ToList();

        return new AttendanceReportDto(scope.ToDto(), year, month, AttendanceGroup(ReportColumns.Total, rows),
            Sorted(rows.GroupBy(r => r.DepartmentName).Select(g => AttendanceGroup(g.Key, g))),
            scope.AllCompanies ? Sorted(rows.GroupBy(r => r.CompanyId).Select(g => AttendanceGroup(scope.CompanyName(g.Key), g))) : new());
    }

    /// <summary>Payroll cost of the months in <paramref name="rows"/>, oldest first.</summary>
    public static PayrollReportDto Payroll(ReportScope scope, IReadOnlyList<ReportPayrollEntry> rows, int months)
    {
        var periods = new List<PayrollPeriodDto>();
        PayrollPeriodDto? previous = null;
        foreach (var g in rows.GroupBy(r => (r.Year, r.Month)).OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month))
        {
            var employees = g.Sum(r => r.Employees);
            var gross = g.Sum(r => r.Gross);
            var period = new PayrollPeriodDto(g.Key.Year, g.Key.Month, employees, gross, g.Sum(r => r.Deductions), g.Sum(r => r.Net),
                employees > 0 ? Math.Round(gross / employees, 2, MidpointRounding.AwayFromZero) : 0,
                previous is { Gross: > 0 } ? Percent(gross - previous.Gross, previous.Gross) : null);
            periods.Add(period);
            previous = period;
        }

        var latest = periods.LastOrDefault();
        var latestRows = latest == null ? new List<ReportPayrollEntry>() : rows.Where(r => r.Year == latest.Year && r.Month == latest.Month).ToList();
        var latestGross = latestRows.Sum(r => r.Gross);
        var totalGross = rows.Sum(r => r.Gross);

        static List<PayrollGroupDto> Sorted(IEnumerable<PayrollGroupDto> groups) =>
            groups.OrderByDescending(g => g.Gross).ThenBy(g => g.Label, StringComparer.OrdinalIgnoreCase).ToList();

        return new PayrollReportDto(scope.ToDto(), months, totalGross, rows.Sum(r => r.Deductions), rows.Sum(r => r.Net), periods,
            latest?.Year, latest?.Month,
            Sorted(latestRows.GroupBy(r => r.DepartmentName)
                .Select(g => new PayrollGroupDto(g.Key, g.Sum(r => r.Employees), g.Sum(r => r.Gross), g.Sum(r => r.Net), Percent(g.Sum(r => r.Gross), latestGross)))),
            scope.AllCompanies
                ? Sorted(rows.GroupBy(r => r.CompanyId).Select(g => new PayrollGroupDto(scope.CompanyName(g.Key),
                    g.GroupBy(r => (r.Year, r.Month)).Select(p => p.Sum(r => r.Employees)).DefaultIfEmpty(0).Max(),
                    g.Sum(r => r.Gross), g.Sum(r => r.Net), Percent(g.Sum(r => r.Gross), totalGross))))
                : new());
    }
}
