using Workora.Domain.Enums;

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

/// <summary>Cached tenancy facts of one tenant.</summary>
public sealed record TenantInfo(int Id, Guid Uuid, string Code, string Name, TenantStatus Status, IReadOnlyList<TenantCompanyInfo> Companies)
{
    /// <summary>Gets a value indicating whether tenant users may sign in.</summary>
    public bool AllowsSignIn => Status is TenantStatus.Trial or TenantStatus.Active or TenantStatus.PastDue or TenantStatus.Expired;

    /// <summary>Gets the current subscription, or <c>null</c> when the tenant has none.</summary>
    public TenantPlanInfo? Plan { get; init; }

    /// <summary>
    /// Gets the effective module codes: plan modules plus enabled overrides minus disabled overrides,
    /// always including the core modules.
    /// </summary>
    public IReadOnlyList<string> Modules { get; init; } = Array.Empty<string>();

    /// <summary>Returns whether <paramref name="moduleCode"/> is licensed to this tenant.</summary>
    public bool HasModule(string moduleCode) => Modules.Contains(moduleCode, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a value indicating whether the tenant is read-only on <paramref name="today"/>:
    /// trial expired, or the grace period after a missed renewal is over.
    /// </summary>
    public bool IsReadOnly(DateOnly today) =>
        Status == TenantStatus.Expired ||
        (Plan != null && (Plan.Status == SubscriptionStatus.Expired ||
                          (Plan.Status == SubscriptionStatus.PastDue && Plan.GraceUntil is { } grace && today > grace)));
}

/// <summary>
/// Cached facts of a tenant's current subscription.
/// </summary>
public sealed record TenantPlanInfo(
    int PlanId,
    string PlanCode,
    string PlanName,
    SubscriptionStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? GraceUntil,
    int SeatLimit,
    int CompanyLimit);

/// <summary>Cached facts of one company inside a tenant.</summary>
public sealed record TenantCompanyInfo(int Id, Guid Uuid, string Code, string Name, bool IsActive);

/// <summary>
/// The data that decides which companies a user may work in.
/// </summary>
/// <param name="UserId">The user's internal id.</param>
/// <param name="TenantId">The user's tenant, or null for platform users.</param>
/// <param name="EmployeeCompanyId">The company of the user's employee record, if any.</param>
/// <param name="Grants">The user's company access rows.</param>
/// <param name="SecurityVersion">The user's security version (claim <c>sv</c>).</param>
/// <param name="IsActive">Whether the user account is active.</param>
public sealed record UserAccessInfo(
    int UserId,
    int? TenantId,
    int? EmployeeCompanyId,
    IReadOnlyList<CompanyGrant> Grants,
    int SecurityVersion = 1,
    bool IsActive = true);

/// <summary>
/// One company access row of a user.
/// </summary>
public sealed record CompanyGrant(int CompanyId, bool IsDefault);
