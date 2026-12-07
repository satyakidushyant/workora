namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for audit logs.</summary>
public static class AuditLogMessages
{
    /// <summary>The entry is not there or belongs to another organization.</summary>
    public const string NotFound = "Audit entry not found.";

    /// <summary>No organization in the request (a platform user outside support mode).</summary>
    public const string NoTenant = "Open an organization to see its audit log.";

    /// <summary>From after to.</summary>
    public const string RangeInvalid = "The start date must be on or before the end date.";

    /// <summary>Page out of range.</summary>
    public const string PageInvalid = "The page must be 1 or more and hold at most 100 entries.";

    /// <summary>Search too long.</summary>
    public const string SearchTooLong = "The search text is too long.";

    /// <summary>Entity name or id missing.</summary>
    public const string EntityRequired = "Name the record whose history you want.";

    /// <summary>Too many rows to export.</summary>
    public const string ExportTooLarge = "More than 10,000 entries match. Narrow the dates or filters.";

    /// <summary>Bad id.</summary>
    public const string ValidIdRequired = "A valid id is required.";

    /// <summary>The live log keeps from 12 to 96 months.</summary>
    public const string KeepMonthsRangeFormat = "Keep the audit log for {0} to {1} months.";

    public const string RetentionLoaded = "Audit log retention loaded.";

    /// <summary>After the keep period changed.</summary>
    public const string RetentionSavedFormat = "The audit log now keeps {0} months. Older months are archived the next time archiving runs.";

    /// <summary>After archiving, e.g. "2 months archived: January 2025, February 2025."</summary>
    public const string ArchivedFormat = "{0} archived: {1}.";

    public const string NothingToArchive = "No month is old enough to archive.";

    public const string ArchiveNotFound = "Archive not found.";

    public const string ArchiveFileMissing = "The archive file could not be found in storage.";

    /// <summary>The stored file no longer matches the checksum taken when it was written.</summary>
    public const string ArchiveChanged = "The archive file has changed since it was written, so it is not served. Contact Workora support.";

    /// <summary>The record kind written to the audit trail when the keep period changes.</summary>
    public const string RetentionRecord = "AuditRetention";
}
