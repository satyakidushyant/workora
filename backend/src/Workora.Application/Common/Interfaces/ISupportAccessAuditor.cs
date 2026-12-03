namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Records platform support access to a tenant in the tenant's audit log (MultiTenancy_Architecture.md MT-P-01).
/// One <c>SupportAccess</c> row per platform user and tenant every 30 minutes, plus a <c>SupportWrite</c> row
/// for every write request.
/// </summary>
public interface ISupportAccessAuditor
{
    /// <summary>Records one support-mode request.</summary>
    Task RecordAsync(SupportAccessEntry entry, CancellationToken cancellationToken = default);
}
