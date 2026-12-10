namespace Workora.Shared.Constants.Infrastructure;

/// <summary>
/// Header names used for platform support mode.
/// </summary>
public static class TenancyHeaders
{
    public const string TenantId = "X-Tenant-Id";
    public const string CompanyId = "X-Company-Id";
    public const string SupportReason = "X-Support-Reason";

    /// <summary>Sent as <c>true</c> by a support session that chose to allow changes (FR-AC.5a); without it support mode is read-only.</summary>
    public const string SupportWrite = "X-Support-Write";
}
