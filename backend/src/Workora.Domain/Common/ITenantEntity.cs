namespace Workora.Domain.Common;

/// <summary>
/// Marks an entity that always belongs to exactly one tenant (organization).
/// The tenant is stamped automatically on insert and can never change afterwards.
/// See backend/docs/MultiTenancy_Architecture.md §3 and §5.
/// </summary>
public interface ITenantEntity
{
    /// <summary>
    /// Gets the owning tenant identifier.
    /// </summary>
    int TenantId { get; }

    /// <summary>
    /// Assigns the owning tenant. Throws when a different tenant is already assigned.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    void AssignTenant(int tenantId);
}
