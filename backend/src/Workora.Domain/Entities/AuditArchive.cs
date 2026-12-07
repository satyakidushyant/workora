using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// One month of an organization's audit trail and sign-ins moved out of the live log into a file (a zip of two CSV files). The rows are
/// deleted from <c>audit_logs</c> and <c>login_audit_logs</c> only together with saving this record; <see cref="Sha256"/> is checked
/// whenever the file is downloaded.
/// </summary>
public class AuditArchive : TenantEntity
{
    /// <summary>Gets the year of the archived month.</summary>
    public int PeriodYear { get; private set; }

    /// <summary>Gets the archived month, 1 to 12 (India time).</summary>
    public int PeriodMonth { get; private set; }

    /// <summary>Gets how many audit trail entries the file holds.</summary>
    public int Entries { get; private set; }

    /// <summary>Gets how many sign-in attempts the file holds.</summary>
    public int SignIns { get; private set; }

    /// <summary>Gets the stored file's id, as file storage returned it.</summary>
    public string FilePath { get; private set; } = null!;

    /// <summary>Gets the file size in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Gets the SHA-256 of the file, lower-case hex.</summary>
    public string Sha256 { get; private set; } = null!;

    /// <summary>Gets when the month was archived.</summary>
    public DateTimeOffset ArchivedAt { get; private set; }

    private AuditArchive() { }

    /// <summary>Records an archived month.</summary>
    public static AuditArchive Create(int periodYear, int periodMonth, int entries, int signIns, string filePath, long sizeBytes, string sha256,
        DateTimeOffset archivedAt) => new()
    {
        PeriodYear = periodYear,
        PeriodMonth = periodMonth,
        Entries = entries,
        SignIns = signIns,
        FilePath = filePath,
        SizeBytes = sizeBytes,
        Sha256 = sha256,
        ArchivedAt = archivedAt,
        IsActive = true
    };
}
