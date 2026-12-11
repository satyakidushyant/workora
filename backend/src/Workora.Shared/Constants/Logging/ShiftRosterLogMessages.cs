namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for rotating shift rosters.</summary>
public static class ShiftRosterLogMessages
{
    public const string FillRunFailed = "The shift roster fill run failed.";
    public const string FillTenantFailed = "Shift roster fill for tenant {TenantId} failed; it will be retried on the next run.";
    public const string FillTenantDone = "Shift roster fill {Today} for tenant {TenantId}: {Rosters} rosters extended.";
}
