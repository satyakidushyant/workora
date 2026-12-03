using Workora.Domain.Exceptions;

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

/// <summary>
/// Base class for non-auditable entities owned by a single tenant.
/// </summary>
public abstract class TenantEntity : BaseEntity, ITenantEntity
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

/// <summary>
/// Base class for non-auditable entities that are platform-level or tenant-owned.
/// </summary>
public abstract class TenantOptionalEntity : BaseEntity, ITenantOptional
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

/// <summary>
/// Shared invariant: a row can never be moved from one tenant to another.
/// </summary>
internal static class TenantGuard
{
    public static void EnsureAssignable(int current, int requested)
    {
        if (requested <= 0)
        {
            throw new DomainException("Tenant identifier must be a positive value.");
        }

        if (current != 0 && current != requested)
        {
            throw new DomainException("An entity cannot be moved to another tenant.");
        }
    }

    public static void EnsureAssignable(int? current, int? requested)
    {
        if (requested is <= 0)
        {
            throw new DomainException("Tenant identifier must be a positive value.");
        }

        if (current.HasValue && current != requested)
        {
            throw new DomainException("An entity cannot be moved to another tenant.");
        }
    }
}
