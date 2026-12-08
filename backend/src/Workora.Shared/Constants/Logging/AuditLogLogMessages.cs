namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for audit archiving.</summary>
public static class AuditLogLogMessages
{
    public const string ArchiveRunFailed = "The audit archive run failed.";
    public const string ArchiveTenantFailed = "Audit archiving for tenant {TenantId} failed; it will be retried on the next run.";
    public const string ArchiveTenantDone = "Audit archiving for tenant {TenantId}: {Months} months archived.";
    public const string LockAlertSkipped = "Alerts about the locked account of user {UserId} could not be prepared and were skipped.";
    public const string ArchiveMonthSkipped = "Audit month {Year}-{Month} of tenant {TenantId} already has an archive; its remaining rows were left in the log.";
}
