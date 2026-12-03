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
