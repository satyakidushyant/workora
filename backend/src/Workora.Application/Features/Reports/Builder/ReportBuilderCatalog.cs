using System.Globalization;
using Workora.Application.Features.Reports.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using M = Workora.Shared.Constants.Messages.ReportBuilderMessages;

namespace Workora.Application.Features.Reports.Builder;

/// <summary>What kind of values a column holds.</summary>
public enum ReportColumnType
{
    /// <summary>Text.</summary>
    Text = 1,

    /// <summary>A number, summed when grouped.</summary>
    Number = 2,

    /// <summary>A day (yyyy-MM-dd).</summary>
    Date = 3
}

/// <summary>What a column's value needs besides the row: company names and today, in India.</summary>
public sealed record ReportRowContext(Func<int, string> CompanyName, DateOnly Today, TimeSpan Offset);

/// <summary>
/// A column of a data set: its key, label and type, how to read it from a row, whether it is chosen at first, and whether only
/// people who see payroll for the whole company may use it.
/// </summary>
public sealed record ReportColumn(string Key, string Label, ReportColumnType Type, Func<object, ReportRowContext, object?> Value, bool IsDefault = false,
    bool NeedsPayroll = false);

/// <summary>A data set of the report builder and its columns. <see cref="HasDates"/> data sets are read for a period.</summary>
public sealed record ReportDataset(string Key, string Label, string Description, bool HasDates, bool NeedsPayroll, IReadOnlyList<ReportColumn> Columns)
{
    /// <summary>The column with this key, or null.</summary>
    public ReportColumn? Column(string? key) => Columns.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
}

/// <summary>The data sets of the report builder (FR-36.3). Only these columns can be read: no free-form queries.</summary>
public static class ReportBuilderCatalog
{
    public const string Employees = "employees";
    public const string Leave = "leave";
    public const string Attendance = "attendance";
    public const string Overtime = "overtime";
    public const string Payslips = "payslips";

    private static ReportColumn Col<T>(string key, string label, ReportColumnType type, Func<T, ReportRowContext, object?> value, bool isDefault = false,
        bool needsPayroll = false) =>
        new(key, label, type, (row, ctx) => value((T)row, ctx), isDefault, needsPayroll);

    private static string Name(string first, string last) => $"{first} {last}".Trim();

    private static string? Time(DateTimeOffset? at, TimeSpan offset) =>
        at?.ToOffset(offset).ToString("HH:mm", CultureInfo.InvariantCulture);

    private static decimal Years(DateOnly from, DateOnly to) =>
        to < from ? 0m : Math.Round((to.DayNumber - from.DayNumber) / 365.25m, 1, MidpointRounding.AwayFromZero);

    /// <summary>A leave or overtime request's status in words.</summary>
    public static string Label(LeaveRequestStatus status) => status switch
    {
        LeaveRequestStatus.PendingManagerApproval => M.WaitingForManager,
        LeaveRequestStatus.PendingHrApproval => M.WaitingForHr,
        LeaveRequestStatus.Approved => M.Approved,
        LeaveRequestStatus.Rejected => M.Rejected,
        _ => M.Cancelled
    };

    /// <summary>An overtime request's status in words.</summary>
    public static string Label(OvertimeRequestStatus status) => status switch
    {
        OvertimeRequestStatus.PendingManagerApproval => M.WaitingForManager,
        OvertimeRequestStatus.PendingHrApproval => M.WaitingForHr,
        OvertimeRequestStatus.Approved => M.Approved,
        OvertimeRequestStatus.Rejected => M.Rejected,
        _ => M.Cancelled
    };

    /// <summary>A day's attendance in words.</summary>
    public static string Label(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Late => M.Late,
        AttendanceStatus.HalfDay => M.HalfDay,
        AttendanceStatus.Absent => M.Absent,
        AttendanceStatus.OnLeave => M.OnLeave,
        AttendanceStatus.Holiday => M.Holiday,
        AttendanceStatus.Weekend => M.WeeklyOff,
        _ => M.Present
    };

    /// <summary>Every data set, in the order the builder lists them.</summary>
    public static readonly IReadOnlyList<ReportDataset> All = new[]
    {
        new ReportDataset(Employees, M.Employees, M.EmployeesNote, false, false, new[]
        {
            Col<ReportEmployeeRow>("code", M.Code, ReportColumnType.Text, (r, _) => r.Code, true),
            Col<ReportEmployeeRow>("name", M.Name, ReportColumnType.Text, (r, _) => Name(r.FirstName, r.LastName), true),
            Col<ReportEmployeeRow>("company", M.Company, ReportColumnType.Text, (r, c) => c.CompanyName(r.CompanyId)),
            Col<ReportEmployeeRow>("department", M.Department, ReportColumnType.Text, (r, _) => r.Department, true),
            Col<ReportEmployeeRow>("designation", M.Designation, ReportColumnType.Text, (r, _) => r.Designation, true),
            Col<ReportEmployeeRow>("branch", M.Branch, ReportColumnType.Text, (r, _) => r.Branch),
            Col<ReportEmployeeRow>("manager", M.Manager, ReportColumnType.Text, (r, _) => r.ManagerFirstName == null ? null : Name(r.ManagerFirstName, r.ManagerLastName ?? string.Empty)),
            Col<ReportEmployeeRow>("gender", M.Gender, ReportColumnType.Text, (r, _) => ReportCalculator.Label(r.Gender)),
            Col<ReportEmployeeRow>("employmentType", M.EmploymentType, ReportColumnType.Text, (r, _) => ReportCalculator.Label(r.EmploymentType)),
            Col<ReportEmployeeRow>("status", M.Status, ReportColumnType.Text, (r, _) => ReportCalculator.Label(r.Status), true),
            Col<ReportEmployeeRow>("hireDate", M.HireDate, ReportColumnType.Date, (r, _) => r.HireDate, true),
            Col<ReportEmployeeRow>("leavingDate", M.LeavingDate, ReportColumnType.Date, (r, _) => r.TerminationDate),
            Col<ReportEmployeeRow>("yearsOfService", M.YearsOfService, ReportColumnType.Number,
                (r, c) => Years(r.HireDate, r.TerminationDate is { } left && left < c.Today ? left : c.Today))
        }),
        new ReportDataset(Leave, M.Leave, M.LeaveNote, true, false, new[]
        {
            Col<ReportLeaveRow>("code", M.Code, ReportColumnType.Text, (r, _) => r.Code, true),
            Col<ReportLeaveRow>("name", M.Name, ReportColumnType.Text, (r, _) => Name(r.FirstName, r.LastName), true),
            Col<ReportLeaveRow>("company", M.Company, ReportColumnType.Text, (r, c) => c.CompanyName(r.CompanyId)),
            Col<ReportLeaveRow>("department", M.Department, ReportColumnType.Text, (r, _) => r.Department),
            Col<ReportLeaveRow>("branch", M.Branch, ReportColumnType.Text, (r, _) => r.Branch),
            Col<ReportLeaveRow>("leaveType", M.LeaveType, ReportColumnType.Text, (r, _) => r.LeaveType, true),
            Col<ReportLeaveRow>("from", M.From, ReportColumnType.Date, (r, _) => r.StartDate, true),
            Col<ReportLeaveRow>("to", M.To, ReportColumnType.Date, (r, _) => r.EndDate, true),
            Col<ReportLeaveRow>("days", M.Days, ReportColumnType.Number, (r, _) => r.Days, true),
            Col<ReportLeaveRow>("status", M.Status, ReportColumnType.Text, (r, _) => Label(r.Status), true),
            Col<ReportLeaveRow>("appliedOn", M.AppliedOn, ReportColumnType.Date, (r, c) => DateOnly.FromDateTime(r.AppliedAt.ToOffset(c.Offset).DateTime))
        }),
        new ReportDataset(Attendance, M.Attendance, M.AttendanceNote, true, false, new[]
        {
            Col<ReportAttendanceRow>("code", M.Code, ReportColumnType.Text, (r, _) => r.Code, true),
            Col<ReportAttendanceRow>("name", M.Name, ReportColumnType.Text, (r, _) => Name(r.FirstName, r.LastName), true),
            Col<ReportAttendanceRow>("company", M.Company, ReportColumnType.Text, (r, c) => c.CompanyName(r.CompanyId)),
            Col<ReportAttendanceRow>("department", M.Department, ReportColumnType.Text, (r, _) => r.Department),
            Col<ReportAttendanceRow>("branch", M.Branch, ReportColumnType.Text, (r, _) => r.Branch),
            Col<ReportAttendanceRow>("date", M.Date, ReportColumnType.Date, (r, _) => r.Date, true),
            Col<ReportAttendanceRow>("status", M.Status, ReportColumnType.Text, (r, _) => Label(r.Status), true),
            Col<ReportAttendanceRow>("checkIn", M.CheckIn, ReportColumnType.Text, (r, c) => Time(r.CheckIn, c.Offset), true),
            Col<ReportAttendanceRow>("checkOut", M.CheckOut, ReportColumnType.Text, (r, c) => Time(r.CheckOut, c.Offset), true),
            Col<ReportAttendanceRow>("hoursWorked", M.HoursWorked, ReportColumnType.Number, (r, _) => r.WorkingHours, true),
            Col<ReportAttendanceRow>("overtimeHours", M.OvertimeHours, ReportColumnType.Number, (r, _) => r.OvertimeHours)
        }),
        new ReportDataset(Overtime, M.Overtime, M.OvertimeNote, true, false, new[]
        {
            Col<ReportOvertimeRow>("code", M.Code, ReportColumnType.Text, (r, _) => r.Code, true),
            Col<ReportOvertimeRow>("name", M.Name, ReportColumnType.Text, (r, _) => Name(r.FirstName, r.LastName), true),
            Col<ReportOvertimeRow>("company", M.Company, ReportColumnType.Text, (r, c) => c.CompanyName(r.CompanyId)),
            Col<ReportOvertimeRow>("department", M.Department, ReportColumnType.Text, (r, _) => r.Department),
            Col<ReportOvertimeRow>("branch", M.Branch, ReportColumnType.Text, (r, _) => r.Branch),
            Col<ReportOvertimeRow>("date", M.Date, ReportColumnType.Date, (r, _) => r.Date, true),
            Col<ReportOvertimeRow>("start", M.Start, ReportColumnType.Text, (r, _) => r.Start.ToString("HH:mm", CultureInfo.InvariantCulture)),
            Col<ReportOvertimeRow>("end", M.End, ReportColumnType.Text, (r, _) => r.End.ToString("HH:mm", CultureInfo.InvariantCulture)),
            Col<ReportOvertimeRow>("hours", M.Hours, ReportColumnType.Number, (r, _) => r.Hours, true),
            Col<ReportOvertimeRow>("status", M.Status, ReportColumnType.Text, (r, _) => Label(r.Status), true),
            Col<ReportOvertimeRow>("paidAmount", M.PaidAmount, ReportColumnType.Number, (r, _) => r.PaidAmount, needsPayroll: true)
        }),
        new ReportDataset(Payslips, M.Payslips, M.PayslipsNote, true, true, new[]
        {
            Col<ReportPayslipRow>("code", M.Code, ReportColumnType.Text, (r, _) => r.Code, true),
            Col<ReportPayslipRow>("name", M.Name, ReportColumnType.Text, (r, _) => r.Name, true),
            Col<ReportPayslipRow>("company", M.Company, ReportColumnType.Text, (r, c) => c.CompanyName(r.CompanyId)),
            Col<ReportPayslipRow>("department", M.Department, ReportColumnType.Text, (r, _) => r.Department, true),
            Col<ReportPayslipRow>("branch", M.Branch, ReportColumnType.Text, (r, _) => r.Branch),
            Col<ReportPayslipRow>("month", M.Month, ReportColumnType.Text, (r, _) => $"{r.Year}-{r.Month:D2}", true),
            Col<ReportPayslipRow>("paidDays", M.PaidDays, ReportColumnType.Number, (r, _) => r.PaidDays),
            Col<ReportPayslipRow>("lopDays", M.LopDays, ReportColumnType.Number, (r, _) => r.LopDays),
            Col<ReportPayslipRow>("gross", M.Gross, ReportColumnType.Number, (r, _) => r.Gross, true),
            Col<ReportPayslipRow>("deductions", M.Deductions, ReportColumnType.Number, (r, _) => r.Deductions, true),
            Col<ReportPayslipRow>("net", M.Net, ReportColumnType.Number, (r, _) => r.Net, true)
        })
    };

    /// <summary>The data set with this key (case ignored), or null.</summary>
    public static ReportDataset? Find(string? key) => All.FirstOrDefault(d => string.Equals(d.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase));
}
