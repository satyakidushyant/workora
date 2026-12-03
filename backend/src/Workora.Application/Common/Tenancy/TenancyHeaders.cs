namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Header names used for platform support mode.
/// </summary>
public static class TenancyHeaders
{
    public const string TenantId = "X-Tenant-Id";
    public const string CompanyId = "X-Company-Id";
    public const string SupportReason = "X-Support-Reason";
}
