using System.Data.Common;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Persistence.Security;
using Workora.Shared.Constants.Messages;

namespace Workora.Persistence.Services;

/// <summary>
/// Writes a tenant's data as a ZIP of CSV files (MultiTenancy_Architecture.md §9.3).
/// Reads with a system-scope context and plain SQL filtered by <c>tenant_id</c>, so every table of the tenant is
/// included whatever the caller's company access.
/// </summary>
public sealed class TenantDataExporter : ITenantDataExporter
{
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly FieldCipher _cipher;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantDataExporter"/> class.
    /// </summary>
    /// <param name="options">The context options.</param>
    /// <param name="cipher">Reads the encrypted numbers: the export is the organization's own copy of its data.</param>
    public TenantDataExporter(DbContextOptions<AppDbContext> options, FieldCipher cipher)
    {
        _options = options;
        _cipher = cipher;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, int>> ExportAsync(int tenantId, Stream output, CancellationToken cancellationToken = default)
    {
        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);
        var tenant = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
                     ?? throw new InvalidOperationException(string.Format(TenancyMessages.TenantDoesNotExistFormat, tenantId));

        var catalog = TenantTableCatalog.From(db.Model);
        var tenantTables = catalog.TenantTables.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var encrypted = EncryptedFields.Columns(db.Model).ToDictionary(c => (c.Table, c.Column), c => c.Field);
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);

        var connection = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var table in catalog.Tables.OrderBy(t => t.Name, StringComparer.Ordinal))
            {
                if (TenantTableCatalog.SecretTables.Contains(table.Name))
                {
                    continue;
                }

                var where = TenantPurgeSql.RowsOfTenant(table, tenantTables);
                if (where is null)
                {
                    continue;
                }

                var columns = table.Columns.Where(c => !TenantTableCatalog.SecretColumns.Contains(c)).ToList();
                var orderBy = columns.Contains("id") ? " ORDER BY \"id\"" : string.Empty;
                var sql = $"SELECT {string.Join(", ", columns.Select(TenantTableCatalog.Quote))} " +
                          $"FROM {TenantTableCatalog.Quote(table.Name)} WHERE {where}{orderBy}";

                var entry = zip.CreateEntry($"{table.Name}.csv", CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await using var writer = new StreamWriter(entryStream, new UTF8Encoding(false));
                counts[table.Name] = await WriteCsvAsync(connection, sql, tenantId, columns,
                    columns.Select(c => encrypted.GetValueOrDefault((table.Name, c))).ToList(), writer, cancellationToken);
            }

            var manifest = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
            await using (var manifestStream = manifest.Open())
            {
                await JsonSerializer.SerializeAsync(manifestStream, new
                {
                    tenant = new { tenant.Uuid, tenant.Code, tenant.Name, Status = tenant.Status.ToString() },
                    exportedAt = DateTimeOffset.UtcNow,
                    format = "CSV, UTF-8, comma separated, header row; timestamps in ISO 8601 UTC",
                    excluded = TenancyMessages.PasswordHashesRefreshTokensAndPassword,
                    tables = counts
                }, new JsonSerializerOptions { WriteIndented = true }, cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        return counts;
    }

    private async Task<int> WriteCsvAsync(
        DbConnection connection, string sql, int tenantId, IReadOnlyList<string> columns, IReadOnlyList<string?> encryptedAs,
        TextWriter writer, CancellationToken cancellationToken)
    {
        await writer.WriteLineAsync(string.Join(",", columns.Select(Escape)));

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "tenant_id";
        parameter.Value = tenantId;
        command.Parameters.Add(parameter);

        var rows = 0;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new string[reader.FieldCount];
        while (await reader.ReadAsync(cancellationToken))
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                if (encryptedAs[i] is { } field && value is string stored) value = _cipher.Decrypt(field, stored);
                values[i] = Escape(Format(value));
            }

            await writer.WriteLineAsync(string.Join(",", values));
            rows++;
        }

        return rows;
    }

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        DateTime d => d.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        DateTimeOffset d => d.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        byte[] bytes => Convert.ToBase64String(bytes),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static string Escape(string value)
    {
        // Leading = + - @ are neutralised so a spreadsheet does not run the cell as a formula.
        if (value.Length > 0 && "=+-@".Contains(value[0]) && !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            value = "'" + value;
        }

        return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
