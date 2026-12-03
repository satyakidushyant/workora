namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Loads (and caches) the tenancy facts needed on every request without going through tenant query filters.
/// </summary>
public interface ITenantSnapshotProvider
{
    /// <summary>Gets a tenant and its companies by tenant uuid, or <c>null</c> when it does not exist.</summary>
    Task<TenantInfo?> GetByUuidAsync(Guid tenantUuid, CancellationToken cancellationToken = default);

    /// <summary>Gets a tenant and its companies by internal id, or <c>null</c> when it does not exist.</summary>
    Task<TenantInfo?> GetByIdAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>Gets the tenant id that owns a company, or <c>null</c> when the company does not exist.</summary>
    Task<int?> GetTenantIdOfCompanyAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets what decides a user's allowed companies: their tenant, employee company and company grants.
    /// Cached; call <see cref="InvalidateUserAccessAsync"/> after changing roles or company access.
    /// </summary>
    Task<UserAccessInfo?> GetUserAccessAsync(Guid userUuid, CancellationToken cancellationToken = default);

    /// <summary>Removes the cached access data of one user.</summary>
    Task InvalidateUserAccessAsync(Guid userUuid, CancellationToken cancellationToken = default);

    /// <summary>Removes the cached snapshot of a tenant (call after status, plan, module or company changes).</summary>
    Task InvalidateAsync(Guid tenantUuid, CancellationToken cancellationToken = default);

    /// <summary>Removes the cached snapshot of a tenant by internal id.</summary>
    Task InvalidateByIdAsync(int tenantId, CancellationToken cancellationToken = default);
}
