using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Data access for plans, tenant subscriptions and module overrides.
/// </summary>
public interface ISubscriptionRepository
{
    /// <summary>Gets a plan with its modules (tracked).</summary>
    Task<SubscriptionPlan?> GetPlanWithModulesAsync(Guid planUuid, CancellationToken cancellationToken = default);

    /// <summary>Gets every plan with its modules (not tracked).</summary>
    Task<IReadOnlyList<SubscriptionPlan>> GetPlansWithModulesAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns whether any subscription, current or past, uses the plan (FR-01.2).</summary>
    Task<bool> IsPlanInUseAsync(int planId, CancellationToken cancellationToken = default);

    /// <summary>Returns whether an active plan other than <paramref name="planId"/> exists.</summary>
    Task<bool> AnyOtherActivePlanAsync(int planId, CancellationToken cancellationToken = default);

    /// <summary>Gets the uuids of tenants whose current subscription uses the plan (to clear their cache).</summary>
    Task<IReadOnlyList<Guid>> GetTenantUuidsOnPlanAsync(int planId, CancellationToken cancellationToken = default);

    /// <summary>Gets the tenant's current subscription with its plan (tracked).</summary>
    Task<TenantSubscription?> GetCurrentAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>Adds a subscription.</summary>
    Task AddAsync(TenantSubscription subscription, CancellationToken cancellationToken = default);

    /// <summary>Gets the tenant's module overrides (tracked).</summary>
    Task<List<TenantModuleOverride>> GetOverridesAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>Adds a module override.</summary>
    Task AddOverrideAsync(TenantModuleOverride moduleOverride, CancellationToken cancellationToken = default);

    /// <summary>Removes a module override.</summary>
    void RemoveOverride(TenantModuleOverride moduleOverride);
}
