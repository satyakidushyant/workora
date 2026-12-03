using Microsoft.EntityFrameworkCore;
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
    public static TenantTableCatalog From(IModel model)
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
}
