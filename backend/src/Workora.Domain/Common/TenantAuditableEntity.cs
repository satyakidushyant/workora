namespace Workora.Domain.Common;

/// <summary>
/// Base class for auditable, soft-deletable entities owned by a single tenant.
/// </summary>
public abstract class TenantAuditableEntity : AuditableEntity, ITenantEntity
{
    /// <inheritdoc />
    public int TenantId { get; private set; }

    /// <inheritdoc />
    public void AssignTenant(int tenantId)
    {
        TenantGuard.EnsureAssignable(TenantId, tenantId);
        TenantId = tenantId;
    }
}
