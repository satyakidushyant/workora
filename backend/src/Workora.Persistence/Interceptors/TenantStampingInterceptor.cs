using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence.Interceptors;

/// <summary>
/// Write-side tenant guard (MultiTenancy_Architecture.md §5.3). Before every save it:
/// <list type="bullet">
/// <item>stamps <c>TenantId</c> on new tenant-owned rows from the current tenant context;</item>
/// <item>rejects writes that would touch another tenant's rows or move a row between tenants;</item>
/// <item>rejects writes to companies the user cannot access;</item>
/// <item>rejects every business write in read-only support mode.</item>
/// </list>
/// The system scope (sign-in, seeding, background jobs) is trusted and skipped.
/// </summary>
public sealed class TenantStampingInterceptor : SaveChangesInterceptor
{
    private const string TenantIdProperty = nameof(ITenantEntity.TenantId);
    private const string CompanyIdProperty = nameof(ICompanyScoped.CompanyId);

    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantStampingInterceptor"/> class.
    /// </summary>
    public TenantStampingInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context == null || _tenantContext.IsSystem)
        {
            return;
        }

        context.ChangeTracker.DetectChanges();

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            var entity = entry.Entity;
            var isTenantOwned = entity is ITenantEntity;
            var isTenantOptional = entity is ITenantOptional;

            if (_tenantContext.IsSupportMode && !_tenantContext.IsSupportWriteAllowed && !IsAuditRecord(entity))
            {
                throw new TenantAccessException(403, TenancyErrorCodes.SupportModeReadOnly,
                    TenancyMessages.SupportModeIsReadOnlyAsk);
            }

            if (!isTenantOwned && !isTenantOptional)
            {
                continue; // platform tables (plans, permissions, tenants) and join tables
            }

            if (entry.State == EntityState.Added)
            {
                StampNewRow(context, entry, isTenantOwned);
            }
            else
            {
                GuardExistingRow(entry);
            }

            if (entity is ICompanyScoped && entry.State != EntityState.Deleted)
            {
                GuardCompany(entry);
            }
        }
    }

    private void StampNewRow(DbContext context, EntityEntry entry, bool isTenantOwned)
    {
        var tenantProperty = entry.Property(TenantIdProperty);
        var current = AsTenantId(tenantProperty.CurrentValue);

        if (_tenantContext.HasTenant)
        {
            var tenantId = _tenantContext.TenantId!.Value;
            if (current is null)
            {
                tenantProperty.CurrentValue = isTenantOwned ? tenantId : (int?)tenantId;
            }
            else if (current != tenantId)
            {
                throw CrossTenantWrite(entry);
            }

            return;
        }

        // Platform scope (SuperAdmin outside support mode): the row must already name its tenant,
        // or belong to a company the tenant can be derived from.
        if (current is not null)
        {
            return;
        }

        if (entry.Entity is ICompanyScoped scoped && scoped.CompanyId > 0)
        {
            var tenantId = context.Set<Company>()
                .IgnoreQueryFilters()
                .Where(c => c.Id == scoped.CompanyId)
                .Select(c => (int?)c.TenantId)
                .FirstOrDefault();

            if (tenantId is not null)
            {
                tenantProperty.CurrentValue = isTenantOwned ? tenantId.Value : tenantId;
                return;
            }
        }

        if (isTenantOwned)
        {
            throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing,
                string.Format(TenancyMessages.NoOrganizationWasSelectedForThisFormat, entry.Metadata.ClrType.Name));
        }

        // Tenant-optional rows created by the platform stay platform-level (TenantId = null).
    }

    private void GuardExistingRow(EntityEntry entry)
    {
        var tenantProperty = entry.Property(TenantIdProperty);
        var original = AsTenantId(tenantProperty.OriginalValue);
        var current = AsTenantId(tenantProperty.CurrentValue);

        if (tenantProperty.IsModified && original != current)
        {
            throw CrossTenantWrite(entry);
        }

        if (_tenantContext.HasTenant && original != _tenantContext.TenantId)
        {
            // Includes platform rows (TenantId = null) such as shared system roles.
            throw CrossTenantWrite(entry);
        }
    }

    private void GuardCompany(EntityEntry entry)
    {
        if (_tenantContext.BypassTenantFilter || !_tenantContext.HasTenant)
        {
            return;
        }

        var companyProperty = entry.Property(CompanyIdProperty);
        if (entry.State == EntityState.Modified && !companyProperty.IsModified)
        {
            return;
        }

        var companyId = (int)companyProperty.CurrentValue!;
        if (!_tenantContext.AllowedCompanyIds.Contains(companyId))
        {
            throw new TenantAccessException(403, TenancyErrorCodes.CompanyAccessDenied,
                TenancyMessages.YouDoNotHaveAccessTo);
        }
    }

    private static bool IsAuditRecord(object entity) => entity is AuditLog or LoginAuditLog;

    private static int? AsTenantId(object? value) => value switch
    {
        int id when id > 0 => id,
        _ => null
    };

    private static TenantAccessException CrossTenantWrite(EntityEntry entry) =>
        new(403, TenancyErrorCodes.CrossTenantWrite,
            string.Format(TenancyMessages.ThisRecordBelongsToAnotherOrganizationFormat, entry.Metadata.ClrType.Name));
}
