using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Metadata;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence.Services;

/// <summary>
/// Describes the tables that hold tenant data, read from the EF Core model, for export and purge.
/// </summary>
internal sealed class TenantTableCatalog
{
    /// <summary>Tables whose content is never exported (secrets).</summary>
    public static readonly IReadOnlySet<string> SecretTables =
        new HashSet<string>(StringComparer.Ordinal) { "refresh_tokens", "password_reset_tokens" };

    /// <summary>Columns never exported (secrets).</summary>
    public static readonly IReadOnlySet<string> SecretColumns =
        new HashSet<string>(StringComparer.Ordinal) { "password_hash", "token_hash" };

    private const string TenantColumn = "tenant_id";

    private TenantTableCatalog(IReadOnlyList<TableInfo> tables)
    {
        Tables = tables;
    }

    /// <summary>Gets every mapped table, tenant tables first in dependency order (dependents before principals).</summary>
    public IReadOnlyList<TableInfo> Tables { get; }

    /// <summary>Gets the tables with a <c>tenant_id</c> column.</summary>
    public IEnumerable<TableInfo> TenantTables => Tables.Where(t => t.HasTenantColumn);

    /// <summary>Builds the catalog from a model.</summary>
    /// <param name="model">The EF model.</param>
    /// <param name="databaseKeys">
    /// Foreign keys the database has but the model does not, such as the composite same-tenant keys added in
    /// migrations; they only add delete-order edges. Pass <c>null</c> when order does not matter (export).
    /// </param>
    public static TenantTableCatalog From(IModel model, IEnumerable<DatabaseForeignKey>? databaseKeys = null)
    {
        var tables = new Dictionary<string, TableInfo>(StringComparer.Ordinal);
        foreach (var entityType in model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (tableName is null || entityType.IsOwned())
            {
                continue;
            }

            var store = StoreObjectIdentifier.Table(tableName, entityType.GetSchema());
            if (!tables.TryGetValue(tableName, out var table))
            {
                table = new TableInfo(tableName);
                tables[tableName] = table;
            }

            foreach (var property in entityType.GetProperties())
            {
                var column = property.GetColumnName(store);
                if (column is not null && !table.Columns.Contains(column))
                {
                    table.Columns.Add(column);
                }
            }

            foreach (var fk in entityType.GetForeignKeys())
            {
                var principalTable = fk.PrincipalEntityType.GetTableName();
                if (principalTable is null)
                {
                    continue;
                }

                var principalStore = StoreObjectIdentifier.Table(principalTable, fk.PrincipalEntityType.GetSchema());
                var columns = fk.Properties.Select(p => p.GetColumnName(store)!).ToArray();
                var principalColumns = fk.PrincipalKey.Properties.Select(p => p.GetColumnName(principalStore)!).ToArray();
                var nullable = fk.Properties.All(p => p.IsNullable);
                table.ForeignKeys.Add(new ForeignKeyInfo(columns, principalTable, principalColumns, nullable));
            }
        }

        foreach (var key in databaseKeys ?? [])
        {
            AddDatabaseKey(tables, key);
        }

        foreach (var table in tables.Values)
        {
            table.HasTenantColumn = table.Columns.Contains(TenantColumn);
        }

        return new TenantTableCatalog(Order(tables));
    }

    /// <summary>
    /// Orders tables so that a table comes before every table it references through a required foreign key
    /// (delete order). Optional references are cleared before deleting, so they do not constrain the order.
    /// </summary>
    /// <summary>
    /// Adds a database foreign key the model lacks. The tenant column of a composite same-tenant key is dropped, so
    /// (company_id, tenant_id) to companies(id, tenant_id) becomes company_id to companies(id).
    /// </summary>
    private static void AddDatabaseKey(Dictionary<string, TableInfo> tables, DatabaseForeignKey key)
    {
        if (!tables.TryGetValue(key.Table, out var table) || !tables.ContainsKey(key.PrincipalTable))
        {
            return;
        }

        var pairs = key.Columns
            .Select((column, i) => (Column: column, Principal: key.PrincipalColumns[i], Nullable: key.ColumnNullable[i]))
            .Where(p => !(p.Column == TenantColumn && p.Principal == TenantColumn))
            .ToList();
        if (pairs.Count == 0)
        {
            return;
        }

        var columns = pairs.Select(p => p.Column).ToArray();
        if (table.ForeignKeys.Any(fk => fk.PrincipalTable == key.PrincipalTable && fk.Columns.SequenceEqual(columns)))
        {
            return;
        }

        table.ForeignKeys.Add(new ForeignKeyInfo(columns, key.PrincipalTable, pairs.Select(p => p.Principal).ToArray(), pairs.All(p => p.Nullable)));
    }

    private static List<TableInfo> Order(Dictionary<string, TableInfo> tables)
    {
        var ordered = new List<TableInfo>();
        var state = new Dictionary<string, int>(StringComparer.Ordinal);

        void Visit(TableInfo table)
        {
            if (state.TryGetValue(table.Name, out var s))
            {
                if (s == 1)
                {
                    throw new InvalidOperationException(string.Format(TenancyMessages.RequiredForeignKeysFormCycleThroughFormat, table.Name));
                }

                return;
            }

            state[table.Name] = 1;

            // Every table that requires this one must be deleted first.
            foreach (var dependent in tables.Values.Where(d => d.Name != table.Name &&
                         d.ForeignKeys.Any(fk => !fk.IsNullable && fk.PrincipalTable == table.Name)))
            {
                Visit(dependent);
            }

            state[table.Name] = 2;
            ordered.Add(table);
        }

        foreach (var table in tables.Values.OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            Visit(table);
        }

        return ordered;
    }

    /// <summary>Returns a quoted identifier.</summary>
    public static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"") + "\"";

    /// <summary>A mapped table.</summary>
    internal sealed class TableInfo
    {
        public TableInfo(string name) => Name = name;

        public string Name { get; }

        public List<string> Columns { get; } = new();

        public List<ForeignKeyInfo> ForeignKeys { get; } = new();

        public bool HasTenantColumn { get; set; }
    }

    /// <summary>A foreign key of a table.</summary>
    internal sealed record ForeignKeyInfo(string[] Columns, string PrincipalTable, string[] PrincipalColumns, bool IsNullable);

    /// <summary>A foreign key as the database has it; <see cref="ColumnNullable"/> says per column whether it allows null.</summary>
    internal sealed record DatabaseForeignKey(string Table, string[] Columns, string PrincipalTable, string[] PrincipalColumns, bool[] ColumnNullable);

    /// <summary>Reads every foreign key of the current schema from the PostgreSQL catalog.</summary>
    public static async Task<IReadOnlyList<DatabaseForeignKey>> ReadDatabaseKeysAsync(DbContext db, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT cl.relname, pcl.relname,
                   array_agg(a.attname::text ORDER BY k.ord), array_agg(pa.attname::text ORDER BY k.ord), array_agg(NOT a.attnotnull ORDER BY k.ord)
            FROM pg_constraint c
            JOIN pg_class cl ON cl.oid = c.conrelid
            JOIN pg_namespace n ON n.oid = cl.relnamespace
            JOIN pg_class pcl ON pcl.oid = c.confrelid
            CROSS JOIN LATERAL unnest(c.conkey, c.confkey) WITH ORDINALITY AS k(col, pcol, ord)
            JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k.col
            JOIN pg_attribute pa ON pa.attrelid = c.confrelid AND pa.attnum = k.pcol
            WHERE c.contype = 'f' AND n.nspname = current_schema()
            GROUP BY c.oid, cl.relname, pcl.relname
            """;

        var connection = db.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        var keys = new List<DatabaseForeignKey>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            keys.Add(new DatabaseForeignKey(
                reader.GetString(0), reader.GetFieldValue<string[]>(2), reader.GetString(1), reader.GetFieldValue<string[]>(3), reader.GetFieldValue<bool[]>(4)));
        }

        return keys;
    }
}
