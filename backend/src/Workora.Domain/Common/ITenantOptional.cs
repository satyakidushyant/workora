namespace Workora.Domain.Common;

/// <summary>
/// Marks an entity that is either platform-level (<c>TenantId == null</c>) or owned by one tenant.
/// Examples: users, roles, refresh tokens, audit logs.
/// </summary>
public interface ITenantOptional
{
    /// <summary>
    /// Gets the owning tenant identifier, or <c>null</c> for platform-level rows.
    /// </summary>
    int? TenantId { get; }

    /// <summary>
    /// Assigns the owning tenant. Throws when a different tenant is already assigned.
    /// </summary>
    /// <param name="tenantId">The tenant identifier, or <c>null</c> for platform-level rows.</param>
    void AssignTenant(int? tenantId);
}
