namespace Workora.Persistence.Services;

/// <summary>
/// SQL fragments that select one tenant's rows. The tenant id is always the parameter <c>@tenant_id</c>.
/// </summary>
internal static class TenantPurgeSql
{
    /// <summary>
    /// Returns the WHERE condition selecting the tenant's rows of <paramref name="table"/>: its own <c>tenant_id</c>,
    /// or, for a table without one (join tables), rows that require a row of a tenant table.
    /// <c>null</c> when the table holds no tenant data.
    /// </summary>
    public static string? RowsOfTenant(TenantTableCatalog.TableInfo table, IReadOnlySet<string> tenantTables)
    {
        if (table.HasTenantColumn)
        {
            return "\"tenant_id\" = @tenant_id";
        }

        var conditions = table.ForeignKeys
            .Where(fk => !fk.IsNullable && tenantTables.Contains(fk.PrincipalTable))
            .Select(fk => References(fk))
            .ToList();

        return conditions.Count == 0 ? null : "(" + string.Join(" OR ", conditions) + ")";
    }

    /// <summary>Returns a condition that is true when the foreign key points at a row of the tenant.</summary>
    public static string References(TenantTableCatalog.ForeignKeyInfo fk)
    {
        var columns = string.Join(", ", fk.Columns.Select(TenantTableCatalog.Quote));
        var principalColumns = string.Join(", ", fk.PrincipalColumns.Select(TenantTableCatalog.Quote));
        return $"({columns}) IN (SELECT {principalColumns} FROM {TenantTableCatalog.Quote(fk.PrincipalTable)} WHERE \"tenant_id\" = @tenant_id)";
    }
}
