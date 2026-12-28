namespace Workora.Domain.Interfaces;

/// <summary>
/// Turns the internal keys written in the audit trail into uuids, and back (FR-AC.17). The trail stores keys, and its rows cannot
/// change; records the API knows by uuid are translated when the trail is read. Unlike the usual lookups this also finds deleted
/// records and records of companies the caller cannot open, because the trail of the whole organization shows those too.
/// </summary>
public interface IAuditRecordIds
{
    /// <summary>The kinds of record the API knows by uuid.</summary>
    IReadOnlyCollection<string> Records { get; }

    /// <summary>The kind of record a field points at.</summary>
    /// <param name="record">The kind of record the field belongs to, e.g. <c>Employee</c>.</param>
    /// <param name="field">The field, e.g. <c>ManagerId</c>.</param>
    /// <returns>The kind of record, or null when the field holds no key of a record known by uuid.</returns>
    string? ReferenceOf(string record, string field);

    /// <summary>Finds the uuids of records, with one query for each kind of record.</summary>
    /// <param name="keys">The kinds of record with their keys.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The uuids found; a record that no longer exists is missing.</returns>
    Task<IReadOnlyDictionary<(string Record, int Id), Guid>> FindUuidsAsync(IEnumerable<(string Record, int Id)> keys,
        CancellationToken cancellationToken = default);

    /// <summary>Finds the key of a record.</summary>
    /// <param name="record">The kind of record; null looks through every kind.</param>
    /// <param name="uuid">The record's uuid.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The kind of record and its key, or null when the organization has no such record.</returns>
    Task<(string Record, int Id)?> FindAsync(string? record, Guid uuid, CancellationToken cancellationToken = default);
}
