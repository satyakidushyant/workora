namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for tenancy.</summary>
public static class TenancyLogMessages
{
    public const string IgnoredTenantCompanyHeadersSentBy = "Ignored tenant/company headers sent by a tenant user on {Path}.";
    public const string SupportModeUserOpenedTenantOn = "Support mode: user {UserId} opened tenant {TenantCode} ({Access}) on {Method} {Path}. Reason: {Reason}";
    public const string TenantLifecycleRunFailed = "The tenant lifecycle run failed.";
    public const string ExportedTenantRowsInTables = "Exported tenant {TenantCode}: {Rows} rows in {Tables} tables.";
    public const string CouldNotWriteSupportAccessAudit = "Could not write the support access audit row for tenant {TenantId}.";
    public const string PurgedTenantRowsInTables = "Purged tenant {TenantCode} ({TenantUuid}): {Rows} rows in {Tables} tables.";
    public const string TenantLifecycleExpiredPastDueSuspended = "Tenant lifecycle {Today}: {Expired} expired, {PastDue} past due, {Suspended} suspended.";
    public const string PurgingTenantFailedItWillBe = "Purging tenant {TenantId} failed; it will be retried on the next run.";
}
