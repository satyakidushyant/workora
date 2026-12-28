using System.Data.Common;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Workora.Application.Common.Auditing;
using Workora.Shared.Constants.Domain;
using Workora.Domain.Entities;

namespace Workora.Persistence.Security;

/// <summary>How many rows one upgrade changed.</summary>
/// <param name="Encrypted">Rows whose numbers were encrypted, or moved to the current key.</param>
/// <param name="Masked">Old audit entries whose copies of the numbers were masked.</param>
public sealed record FieldEncryptionResult(int Encrypted, int Masked);

/// <summary>
/// Brings stored bank and identity numbers under the current key at startup (FR-13.3): plain ones are encrypted, ones under the
/// previous key are encrypted again, and copies in old audit entries are masked. All in one transaction, so it happens fully or not at
/// all; when everything is done it finds nothing to do.
/// </summary>
public static class FieldEncryptionUpgrade
{
    private const int PageSize = 500;

    // Instances starting together take turns.
    private const long LockKey = 0x576F726B6F7261;

    /// <summary>Runs the upgrade.</summary>
    /// <param name="db">A context that sees every tenant.</param>
    /// <param name="cipher">The cipher.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What changed.</returns>
    /// <exception cref="FieldEncryptionException">The data is under another key, or could not be converted; nothing was changed.</exception>
    public static async Task<FieldEncryptionResult> RunAsync(AppDbContext db, FieldCipher cipher, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await using (var wait = Command(db, transaction, "SELECT pg_advisory_xact_lock(@key)", ("key", LockKey)))
            {
                await wait.ExecuteNonQueryAsync(cancellationToken);
            }

            var encrypted = 0;
            foreach (var table in EncryptedFields.Columns(db.Model).GroupBy(c => c.Table))
            {
                encrypted += await EncryptTableAsync(db, transaction, cipher, table.Key, table.Select(c => (c.Column, c.Field)).ToList(), cancellationToken);
            }

            var masked = await MaskAuditAsync(db, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new FieldEncryptionResult(encrypted, masked);
        }
        catch (Exception e) when (e is not FieldEncryptionException and not OperationCanceledException)
        {
            throw new FieldEncryptionException(FieldEncryptionMessages.UpgradeFailed, e);
        }
    }

    private static async Task<int> EncryptTableAsync(AppDbContext db, IDbContextTransaction transaction, FieldCipher cipher, string table,
        IReadOnlyList<(string Column, string Field)> columns, CancellationToken cancellationToken)
    {
        var select = $"SELECT id, {string.Join(", ", columns.Select(c => Quote(c.Column)))} FROM {Quote(table)} WHERE id > @after AND (" +
                     string.Join(" OR ", columns.Select(c => $"{Quote(c.Column)} NOT LIKE @current")) + $") ORDER BY id LIMIT {PageSize}";
        var update = $"UPDATE {Quote(table)} SET {string.Join(", ", columns.Select((c, i) => $"{Quote(c.Column)} = @v{i}"))} WHERE id = @id";
        var (changed, after) = (0, 0);
        while (true)
        {
            var rows = new List<(int Id, string?[] Values)>();
            await using (var read = Command(db, transaction, select, ("after", after), ("current", cipher.CurrentPrefix + "%")))
            await using (var reader = await read.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    rows.Add((reader.GetInt32(0), columns.Select((_, i) => reader.IsDBNull(i + 1) ? null : reader.GetString(i + 1)).ToArray()));
                }
            }

            foreach (var (id, values) in rows)
            {
                var parameters = columns.Select((c, i) =>
                    ($"v{i}", values[i] is { } v ? (object)cipher.Encrypt(c.Field, cipher.Decrypt(c.Field, v)) : DBNull.Value)).Append(("id", id));
                await using var write = Command(db, transaction, update, parameters.ToArray());
                await write.ExecuteNonQueryAsync(cancellationToken);
            }

            changed += rows.Count;
            if (rows.Count < PageSize) return changed;
            after = rows[^1].Id;
        }
    }

    private static async Task<int> MaskAuditAsync(AppDbContext db, IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        var changed = 0;
        foreach (var (entity, properties) in EncryptedFields.All)
        {
            var pattern = $"\"({string.Join("|", properties)})\":\"(?!{string.Concat(AuditLimits.Masked.Select(c => $"[{c}]"))}\")";
            const string select = "SELECT id, old_values, new_values FROM audit_logs WHERE entity_name = @entity AND (old_values ~ @pattern OR new_values ~ @pattern)";
            var rows = new List<(int Id, string? Old, string? New)>();
            await using (var read = Command(db, transaction, select, ("entity", entity.Name), ("pattern", pattern)))
            await using (var reader = await read.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    rows.Add((reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
                }
            }

            foreach (var (id, old, @new) in rows)
            {
                await using var write = Command(db, transaction, "UPDATE audit_logs SET old_values = @old, new_values = @new WHERE id = @id",
                    ("old", (object?)Mask(old, properties) ?? DBNull.Value), ("new", (object?)Mask(@new, properties) ?? DBNull.Value), ("id", id));
                await write.ExecuteNonQueryAsync(cancellationToken);
            }

            changed += rows.Count;
        }

        return changed;
    }

    /// <summary>Masks these fields in the values of an audit entry; the others stay as they are.</summary>
    internal static string? Mask(string? json, IReadOnlyCollection<string> fields)
    {
        if (json == null || JsonNode.Parse(json) is not JsonObject values) return json;
        foreach (var field in fields.Where(f => values[f] != null)) values[field] = AuditLimits.Masked;
        return JsonSerializer.Serialize(values);
    }

    private static string Quote(string name) => $"\"{name}\"";

    private static DbCommand Command(AppDbContext db, IDbContextTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return command;
    }
}
