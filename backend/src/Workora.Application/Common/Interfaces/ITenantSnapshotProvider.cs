using Workora.Domain.Enums;

namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Loads (and caches) the tenancy facts needed on every request without going through tenant query filters.
/// </summary>
public interface ITenantSnapshotProvider
{
    /// <summary>Gets a tenant and its companies by tenant uuid, or <c>null</c> when it does not exist.</summary>
    Task<TenantInfo?> GetByUuidAsync(Guid tenantUuid, CancellationToken ct = default);

    /// <summary>Gets a tenant and its companies by internal id, or <c>null</c> when it does not exist.</summary>
    Task<TenantInfo?> GetByIdAsync(int tenantId, CancellationToken ct = default);

    /// <summary>Gets the tenant id that owns a company, or <c>null</c> when the company does not exist.</summary>
    Task<int?> GetTenantIdOfCompanyAsync(int companyId, CancellationToken ct = default);

    /// <summary>Gets the company id of the employee linked to a user, if any.</summary>
    Task<int?> GetEmployeeCompanyIdOfUserAsync(int userId, CancellationToken ct = default);

    /// <summary>Removes the cached snapshot of a tenant (call after status or company changes).</summary>
    Task InvalidateAsync(Guid tenantUuid, CancellationToken ct = default);
}

/// <summary>Cached tenancy facts of one tenant.</summary>
public sealed record TenantInfo(int Id, Guid Uuid, string Code, string Name, TenantStatus Status, IReadOnlyList<TenantCompanyInfo> Companies)
{
    /// <summary>Gets a value indicating whether tenant users may sign in.</summary>
    public bool AllowsSignIn => Status is TenantStatus.Trial or TenantStatus.Active or TenantStatus.PastDue or TenantStatus.Expired;
}

/// <summary>Cached facts of one company inside a tenant.</summary>
public sealed record TenantCompanyInfo(int Id, Guid Uuid, string Code, string Name, bool IsActive);
