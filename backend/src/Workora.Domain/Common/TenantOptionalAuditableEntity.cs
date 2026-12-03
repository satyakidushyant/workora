namespace Workora.Domain.Common;

/// <summary>
/// Base class for auditable entities that are platform-level or tenant-owned.
/// </summary>
public abstract class TenantOptionalAuditableEntity : AuditableEntity, ITenantOptional
{
    /// <inheritdoc />
    public int? TenantId { get; private set; }

    /// <inheritdoc />
    public void AssignTenant(int? tenantId)
    {
        TenantGuard.EnsureAssignable(TenantId, tenantId);
        TenantId = tenantId;
    }
}
