namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for the daily reminders.</summary>
public static class ReminderLogMessages
{
    public const string RunFailed = "The reminder run failed.";
    public const string TenantFailed = "Reminders for tenant {TenantId} failed; they will be retried on the next run.";
    public const string CompanyDone = "Reminders for company {CompanyId}: {MissedPunches} missed punches, {Documents} documents, {Summaries} HR summaries.";
}
