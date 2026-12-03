namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Applies subscription date rules to every tenant (MultiTenancy_Architecture.md §9.1):
/// trial over → Expired; paid period over → PastDue; grace period over → Suspended.
/// </summary>
public interface ITenantLifecycleRunner
{
    /// <summary>Runs the rules for <paramref name="today"/> and returns what changed.</summary>
    Task<TenantLifecycleResult> RunAsync(DateOnly today, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of one lifecycle run.
/// </summary>
/// <param name="Expired">Tenants whose trial expired.</param>
/// <param name="PastDue">Tenants that became past due.</param>
/// <param name="Suspended">Tenants suspended after the grace period.</param>
public sealed record TenantLifecycleResult(int Expired, int PastDue, int Suspended, int Purged = 0);
