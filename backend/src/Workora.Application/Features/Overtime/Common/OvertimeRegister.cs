using System.Globalization;
using System.Text;
using Workora.Application.Common.Identifiers;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Overtime.Common;

/// <summary>Builds the monthly overtime pay register and its CSV file.</summary>
public static class OvertimeRegister
{
    /// <summary>
    /// Groups approved overtime by employee (by name), each line with the payroll month that paid it, if any.
    /// </summary>
    public static OvertimeRegisterDto Build(int year, int month, IEnumerable<OvertimeRequest> approved,
        IReadOnlyDictionary<int, (int Month, int Year)> runPeriods, IReadOnlyDictionary<int, Guid> runs, int pendingRequests)
    {
        var rows = approved
            .GroupBy(o => o.EmployeeId)
            .Select(g =>
            {
                var e = g.First().Employee;
                var lines = g.OrderBy(o => o.OvertimeDate).ThenBy(o => o.StartTime).Select(o =>
                {
                    var paid = o.PayrollRunId is int run && runPeriods.TryGetValue(run, out var p) ? p : ((int Month, int Year)?)null;
                    return new OvertimeRegisterLineDto(o.Uuid, o.OvertimeDate, o.StartTime, o.EndTime, o.HoursRequested,
                        o.PayrollRunId.HasValue ? o.PaidAmount : null, runs.PaidBy(o.PayrollRunId), paid?.Month, paid?.Year);
                }).ToList();
                var paidLines = lines.Where(l => l.PayrollRunId.HasValue).ToList();
                return new OvertimeRegisterRowDto(
                    e?.Uuid ?? Guid.Empty,
                    e?.EmployeeCode ?? string.Empty,
                    e != null ? $"{e.FirstName} {e.LastName}".Trim() : string.Empty,
                    e?.Department?.Name,
                    lines.Sum(l => l.Hours),
                    paidLines.Sum(l => l.Hours),
                    paidLines.Sum(l => l.Amount ?? 0m),
                    lines.Where(l => !l.PayrollRunId.HasValue).Sum(l => l.Hours),
                    lines);
            })
            .OrderBy(r => r.EmployeeName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.EmployeeCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new OvertimeRegisterDto(year, month,
            rows.Sum(r => r.Hours), rows.Sum(r => r.PaidHours), rows.Sum(r => r.PaidAmount), rows.Sum(r => r.AwaitingHours),
            pendingRequests, rows);
    }

    /// <summary>The register as CSV: one line per request, then a total line.</summary>
    public static string ToCsv(OvertimeRegisterDto register)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("Employee code,Employee,Department,Date,Start,End,Hours,Status,Paid in,Amount\n");
        foreach (var row in register.Rows)
        {
            foreach (var l in row.Lines)
            {
                var paidIn = l.PaidInMonth is int m && l.PaidInYear is int y
                    ? new DateTime(y, m, 1).ToString("MMMM yyyy", inv) : string.Empty;
                sb.Append(string.Join(',',
                    Field(row.EmployeeCode), Field(row.EmployeeName), Field(row.DepartmentName ?? string.Empty),
                    l.Date.ToString("yyyy-MM-dd", inv), l.StartTime.ToString("HH:mm", inv), l.EndTime.ToString("HH:mm", inv),
                    l.Hours.ToString("0.##", inv),
                    l.PayrollRunId.HasValue ? OvertimeMessages.RegisterStatusPaid : OvertimeMessages.RegisterStatusAwaiting,
                    Field(paidIn), l.Amount?.ToString("0.00", inv) ?? string.Empty)).Append('\n');
            }
        }

        sb.Append(string.Join(',', OvertimeMessages.RegisterTotal, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
            register.ApprovedHours.ToString("0.##", inv), string.Empty, string.Empty, register.PaidAmount.ToString("0.00", inv))).Append('\n');
        return sb.ToString();
    }

    /// <summary>The file name of a month's register.</summary>
    public static string FileName(int year, int month) => string.Format(CultureInfo.InvariantCulture, "Overtime_register_{0}_{1:D2}.csv", year, month);

    /// <summary>A CSV field, quoted when it holds a comma, quote or line break; a leading formula sign is neutralised.</summary>
    public static string Field(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0]))
        {
            value = "'" + value;
        }

        return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
