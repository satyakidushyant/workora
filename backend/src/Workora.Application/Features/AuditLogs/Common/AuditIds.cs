using System.Globalization;
using Workora.Application.Common.Auditing;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.AuditLogs.Common;

/// <summary>
/// The uuids behind the keys of a page of audit entries (FR-AC.17): the records themselves, who changed them, and the records their
/// fields point at.
/// </summary>
public sealed class AuditIds
{
    private readonly IAuditRecordIds _ids;
    private readonly IReadOnlyDictionary<(string Record, int Id), Guid> _uuids;

    private AuditIds(IAuditRecordIds ids, IReadOnlyDictionary<(string Record, int Id), Guid> uuids)
    {
        _ids = ids;
        _uuids = uuids;
    }

    /// <summary>Reads the uuids the entries need, with one query for each kind of record.</summary>
    /// <param name="ids">The lookup.</param>
    /// <param name="entries">The entries.</param>
    /// <param name="withChanges">Whether the changed fields are shown too.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The uuids.</returns>
    public static async Task<AuditIds> LoadAsync(IAuditRecordIds ids, IReadOnlyCollection<AuditLog> entries, bool withChanges,
        CancellationToken cancellationToken)
    {
        var keys = new HashSet<(string Record, int Id)>();
        void Add(string? record, string? value)
        {
            if (record != null && Key(value) is int id) keys.Add((record, id));
        }

        foreach (var entry in entries)
        {
            Add(entry.EntityName, entry.EntityId);
            if (entry.UserId is int user) keys.Add((nameof(User), user));
            if (!withChanges) continue;
            foreach (var change in AuditRules.Changes(entry.OldValues, entry.NewValues))
            {
                if (Key(change.Old) == null && Key(change.New) == null) continue;
                var target = ids.ReferenceOf(entry.EntityName, change.Field);
                Add(target, change.Old);
                Add(target, change.New);
            }
        }

        return new AuditIds(ids, await ids.FindUuidsAsync(keys, cancellationToken));
    }

    /// <summary>The id of the changed record: its uuid, or its number for a record the API still knows by number.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The id, or null when the record is gone or has no id of its own (a link between two records).</returns>
    public string? RecordId(AuditLog entry)
    {
        if (entry.EntityId == null || entry.EntityId.Contains(AuditKeySeparator)) return null;
        return _ids.Records.Contains(entry.EntityName) ? Uuid(entry.EntityName, entry.EntityId) : entry.EntityId;
    }

    /// <summary>Who made the change.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The user's uuid, or null when there is none.</returns>
    public Guid? UserId(AuditLog entry) => entry.UserId is int id && _uuids.TryGetValue((nameof(User), id), out var uuid) ? uuid : null;

    /// <summary>The changed fields, with uuids for the fields that point at a record known by uuid.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The changes.</returns>
    public IReadOnlyList<AuditChange> Changes(AuditLog entry) =>
        AuditRules.Changes(entry.OldValues, entry.NewValues)
            .Select(c => (Key(c.Old) == null && Key(c.New) == null) || _ids.ReferenceOf(entry.EntityName, c.Field) is not { } target
                ? c
                : new AuditChange(c.Field, Uuid(target, c.Old), Uuid(target, c.New)))
            .ToList();

    private const char AuditKeySeparator = ':';

    private string? Uuid(string record, string? value) =>
        Key(value) is int id && _uuids.TryGetValue((record, id), out var uuid) ? uuid.ToString() : null;

    private static int? Key(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
}
