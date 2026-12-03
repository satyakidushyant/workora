using Workora.Domain.Enums;

namespace Workora.Application.Common.Interfaces;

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
