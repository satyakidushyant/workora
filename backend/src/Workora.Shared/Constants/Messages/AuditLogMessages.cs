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
}
