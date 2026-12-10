using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence.Services;

/// <summary>
/// Deletes every row of a cancelled tenant (MultiTenancy_Architecture.md §9.3). Runs in one transaction:
/// optional references to the tenant's rows are cleared first, then tables are emptied of the tenant's rows with
/// dependents before principals. The tenant row stays as a platform record and is marked purged.
/// </summary>
public sealed class TenantDataPurger : ITenantDataPurger
{
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly ILogger<TenantDataPurger> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantDataPurger"/> class.
    /// </summary>
    public TenantDataPurger(DbContextOptions<AppDbContext> options, ITenantSnapshotProvider snapshots, ILogger<TenantDataPurger> logger)
    {
        _options = options;
        _snapshots = snapshots;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, int>> PurgeAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
                     ?? throw new InvalidOperationException(string.Format(TenancyMessages.TenantDoesNotExistFormat, tenantId));
        if (tenant.Status != TenantStatus.Cancelled)
        {
            throw new InvalidOperationException(string.Format(TenancyMessages.TenantIsNotCancelledAndCannotFormat, tenant.Code));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // The model plus the keys only the database has (same-tenant composite keys from migrations), so that
        // every table is emptied before the tables it points to.
        var catalog = TenantTableCatalog.From(db.Model, await TenantTableCatalog.ReadDatabaseKeysAsync(db, cancellationToken));
        var tenantTables = catalog.TenantTables.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);

        // 1. Clear optional references to the tenant's rows (self references, cycles, platform rows pointing in).
        foreach (var table in catalog.Tables)
        {
            foreach (var fk in table.ForeignKeys.Where(fk => fk.IsNullable && tenantTables.Contains(fk.PrincipalTable)))
            {
                var set = string.Join(", ", fk.Columns.Select(c => $"{TenantTableCatalog.Quote(c)} = NULL"));
                await ExecuteAsync(db, $"UPDATE {TenantTableCatalog.Quote(table.Name)} SET {set} WHERE {TenantPurgeSql.References(fk)}", tenantId, cancellationToken);
            }
        }

        // 2. Delete the tenant's rows, dependents first.
        foreach (var table in catalog.Tables)
        {
            var where = TenantPurgeSql.RowsOfTenant(table, tenantTables);
            if (where is null)
            {
                continue;
            }

            var deleted = await ExecuteAsync(db, $"DELETE FROM {TenantTableCatalog.Quote(table.Name)} WHERE {where}", tenantId, cancellationToken);
            if (deleted > 0)
            {
                counts[table.Name] = deleted;
            }
        }

        // 3. Keep the tenant row as a platform record and leave a platform audit entry.
        var now = DateTimeOffset.UtcNow;
        tenant.MarkPurged(now);
        db.AuditLogs.Add(AuditLog.Create(
            "TenantDataPurged",
            "Tenant",
            tenant.Uuid.ToString(),
            newValues: System.Text.Json.JsonSerializer.Serialize(new { tenant.Code, rows = counts.Values.Sum(), purgedAt = now })));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);
        _logger.LogWarning(TenancyLogMessages.PurgedTenantRowsInTables,
            tenant.Code, tenant.Uuid, counts.Values.Sum(), counts.Count);

        return counts;
    }

    private static Task<int> ExecuteAsync(AppDbContext db, string sql, int tenantId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync(sql, new object[] { new NpgsqlParameter("tenant_id", tenantId) }, cancellationToken);
}
