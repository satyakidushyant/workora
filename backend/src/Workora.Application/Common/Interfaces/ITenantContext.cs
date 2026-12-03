using Workora.Domain.Enums;

namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Tenant scope of the current request or job. Populated once per request by the tenant resolution middleware.
/// Handlers read it; they never compute the tenant themselves. See MultiTenancy_Architecture.md §4.
/// </summary>
public interface ITenantContext
{
    /// <summary>Gets the internal tenant id, or <c>null</c> when the request has no tenant (anonymous, platform scope).</summary>
    int? TenantId { get; }

    /// <summary>Gets the public tenant uuid.</summary>
    Guid? TenantUuid { get; }

    /// <summary>Gets the tenant lifecycle status.</summary>
    TenantStatus? TenantStatus { get; }

    /// <summary>Gets the active company id.</summary>
    int? CompanyId { get; }

    /// <summary>Gets the active company uuid.</summary>
    Guid? CompanyUuid { get; }

    /// <summary>Gets the companies the caller may read and write.</summary>
    IReadOnlyCollection<int> AllowedCompanyIds { get; }

    /// <summary>Gets a value indicating whether the caller is a platform user (no tenant of their own).</summary>
    bool IsPlatformUser { get; }

    /// <summary>Gets a value indicating whether a platform user is acting inside a tenant (support mode).</summary>
    bool IsSupportMode { get; }

    /// <summary>Gets a value indicating whether writes are allowed in support mode.</summary>
    bool IsSupportWriteAllowed { get; }

    /// <summary>Gets a value indicating whether the code runs as the system (seeder, sign-in, background job).</summary>
    bool IsSystem { get; }

    /// <summary>Gets a value indicating whether tenant query filters are bypassed (system or platform scope outside support mode).</summary>
    bool BypassTenantFilter { get; }

    /// <summary>Gets a value indicating whether a tenant is set.</summary>
    bool HasTenant { get; }

    /// <summary>
    /// Gets a value indicating whether the caller may see sensitive data (bank details, document files).
    /// False only in support mode without <c>superadmin.tenant.sensitive</c> (MT-P-03).
    /// </summary>
    bool CanViewSensitiveData { get; }
}

/// <summary>
/// Write side of <see cref="ITenantContext"/>. Used only by the middleware, sign-in handlers, seeders, jobs and tests.
/// </summary>
public interface ITenantContextSetter
{
    /// <summary>Sets a tenant scope (tenant user or platform support mode).</summary>
    void SetTenant(TenantContextSnapshot snapshot);

    /// <summary>Sets platform scope for a platform user outside support mode (filters bypassed).</summary>
    void SetPlatform();

    /// <summary>Runs as the system: filters bypassed, no automatic tenant stamping.</summary>
    void SetSystem();

    /// <summary>
    /// Adds a company the current request has just created to the allowed companies of this request,
    /// so rows of the new company can be written in the same request. No effect without a tenant.
    /// </summary>
    void AddAllowedCompany(int companyId);
}

/// <summary>
/// Values used to populate a tenant scope.
/// </summary>
public sealed record TenantContextSnapshot(
    int TenantId,
    Guid TenantUuid,
    TenantStatus TenantStatus,
    int? CompanyId,
    Guid? CompanyUuid,
    IReadOnlyCollection<int> AllowedCompanyIds,
    bool IsPlatformUser = false,
    bool IsSupportMode = false,
    bool IsSupportWriteAllowed = false,
    bool IsSupportSensitiveAllowed = false);
