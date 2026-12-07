namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for leave.</summary>
public static class LeaveLogMessages
{
    public const string LeaveAccrualRunFailed = "The leave accrual run failed.";
    public const string LeaveAccrualTenantFailed = "Leave accrual for tenant {TenantId} failed; it will be retried on the next run.";
    public const string LeaveAccrualCompanyDone = "Leave accrual {Today} for company {CompanyId}: {Credited} balances credited ({CreditedDays} days), {Carried} carried forward ({CarriedDays} days).";
}
