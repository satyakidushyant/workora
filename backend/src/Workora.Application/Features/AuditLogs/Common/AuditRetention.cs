using System.Globalization;
using System.Text;
using Workora.Domain.Entities;

namespace Workora.Application.Features.AuditLogs.Common;

/// <summary>
/// Which months of the audit log are archived and how an archive's CSV files are written (pure). Months are India months; the live log
/// keeps the current month and the <see cref="Tenant.AuditKeepMonths"/> whole months before it.
/// </summary>
public static class AuditRetention
{
    /// <summary>India time, in which audit months start.</summary>
    public static readonly TimeSpan India = TimeSpan.FromHours(5.5);

    /// <summary>The most months one run archives, so a first run on an old log stays short; the next run carries on.</summary>
    public const int MaxMonthsPerRun = 24;

    /// <summary>Rows read from the database at a time while writing an archive.</summary>
    public const int BatchSize = 2000;

    /// <summary>The first day kept in the live log: entries before it are archived.</summary>
    public static DateOnly ArchiveBefore(DateTimeOffset now, int keepMonths)
    {
        var local = now.ToOffset(India);
        return new DateOnly(local.Year, local.Month, 1).AddMonths(-keepMonths);
    }

    /// <summary>The start of an India day, in UTC.</summary>
    public static DateTimeOffset Start(DateOnly day) => new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), India).ToUniversalTime();

    /// <summary>The first day of the India month <paramref name="at"/> falls in.</summary>
    public static DateOnly MonthOf(DateTimeOffset at)
    {
        var local = at.ToOffset(India);
        return new DateOnly(local.Year, local.Month, 1);
    }

    /// <summary>The months from the one holding <paramref name="oldest"/> up to, not including, the month of <paramref name="before"/>.</summary>
    public static IReadOnlyList<DateOnly> DueMonths(DateTimeOffset? oldest, DateOnly before)
    {
        var months = new List<DateOnly>();
        if (oldest is not { } first) return months;
        for (var m = MonthOf(first); m < before; m = m.AddMonths(1)) months.Add(m);
        return months;
    }

    /// <summary>"January 2025".</summary>
    public static string MonthName(int year, int month) => new DateOnly(year, month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>"2025-01", as used in file names.</summary>
    public static string MonthKey(int year, int month) => $"{year:D4}-{month:D2}";

    /// <summary>A time in India time with its offset, e.g. 2025-01-31 18:05:09 +05:30.</summary>
    public static string Time(DateTimeOffset at) => at.ToOffset(India).ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);

    /// <summary>The columns of the audit trail file.</summary>
    public static readonly string[] EntryHeader =
        { "Id", "Time", "Action", "Record", "Record id", "Company id", "User id", "User email", "Via support", "IP address", "Browser", "Before", "After" };

    /// <summary>The columns of the sign-ins file.</summary>
    public static readonly string[] SignInHeader = { "Id", "Time", "Email", "Signed in", "IP address", "Browser", "Details", "User id" };

    /// <summary>One audit trail entry as CSV cells.</summary>
    public static string?[] EntryRow(AuditLog e) =>
    [
        Num(e.Id), Time(e.Timestamp), e.Action, e.EntityName, e.EntityId, Num(e.CompanyId), Num(e.UserId), e.ActorEmail,
        e.ViaSupport ? "Yes" : "No", e.IpAddress, e.UserAgent, e.OldValues, e.NewValues
    ];

    /// <summary>One sign-in attempt as CSV cells.</summary>
    public static string?[] SignInRow(LoginAuditLog s) =>
        [Num(s.Id), Time(s.CreatedAt), s.Email, s.IsSuccess ? "Yes" : "No", s.IpAddress, s.UserAgent, s.Details, Num(s.UserId)];

    private static string? Num(int? n) => n?.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// One CSV line (RFC 4180): cells with a comma, quote or line break are quoted, quotes doubled. A cell starting with =, +, - or @
    /// gets a leading apostrophe so a spreadsheet does not run it as a formula; numbers and times are written by Workora and never start so,
    /// except a negative number, which audit files do not hold.
    /// </summary>
    public static string Csv(IEnumerable<string?> cells)
    {
        var line = new StringBuilder();
        var first = true;
        foreach (var raw in cells)
        {
            if (!first) line.Append(',');
            first = false;
            var cell = raw ?? string.Empty;
            if (cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@') cell = "'" + cell;
            if (cell.IndexOfAny([',', '"', '\n', '\r']) >= 0) line.Append('"').Append(cell.Replace("\"", "\"\"")).Append('"');
            else line.Append(cell);
        }
        return line.ToString();
    }
}
