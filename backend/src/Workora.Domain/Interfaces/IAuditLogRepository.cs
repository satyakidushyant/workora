using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Filters of the audit log; every one is optional. <c>EntityId</c> is the internal key; <c>ExceptEntityNames</c> leaves kinds of record out.
/// </summary>
public sealed record AuditLogFilter(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    string? EntityName = null,
    string? EntityId = null,
    string? Action = null,
    int? UserId = null,
    int? CompanyId = null,
    string? Search = null,
    IReadOnlyCollection<string>? ExceptEntityNames = null);

/// <summary>
/// Repository for the audit trail and sign-in history. Every read names the tenant; rows of other tenants and platform rows
/// (no tenant) are never returned.
/// </summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    /// <summary>A page of the tenant's audit entries, newest first, with the total.</summary>
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetPagedAsync(int tenantId, AuditLogFilter filter, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Up to <paramref name="max"/> entries for an export, newest first, with the total matching.</summary>
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetForExportAsync(int tenantId, AuditLogFilter filter, int max,
        CancellationToken cancellationToken = default);

    /// <summary>One of the tenant's entries.</summary>
    Task<AuditLog?> GetAsync(int tenantId, int id, CancellationToken cancellationToken = default);

    /// <summary>The record names, actions and people found in the tenant's audit log, for the filters.</summary>
    Task<(IReadOnlyList<string> EntityNames, IReadOnlyList<string> Actions, IReadOnlyList<(int Id, string Email)> Users)> GetOptionsAsync(
        int tenantId, CancellationToken cancellationToken = default);

    /// <summary>A page of the tenant's sign-in attempts, newest first, with the total and the failed count.</summary>
    Task<(IReadOnlyList<LoginAuditLog> Items, int TotalCount, int Failed)> GetSignInsPagedAsync(int tenantId, DateTimeOffset? from,
        DateTimeOffset? to, bool? success, string? search, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Stores a sign-in attempt.</summary>
    Task AddSignInAsync(LoginAuditLog entry, CancellationToken cancellationToken = default);

    /// <summary>The earliest time of the tenant's audit trail entries and sign-ins, or null when it has none.</summary>
    Task<DateTimeOffset?> GetOldestAsync(int tenantId, CancellationToken cancellationToken = default);

    /// <summary>How many of the tenant's audit trail entries and sign-ins fall in <c>[from, to)</c>.</summary>
    Task<(int Entries, int SignIns)> CountBetweenAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    /// <summary>Up to <paramref name="take"/> of the tenant's audit trail entries in <c>[from, to)</c> with an id above <paramref name="afterId"/>, by id.</summary>
    Task<IReadOnlyList<AuditLog>> GetEntryBatchAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int afterId, int take,
        CancellationToken cancellationToken = default);

    /// <summary>Up to <paramref name="take"/> of the tenant's sign-ins in <c>[from, to)</c> with an id above <paramref name="afterId"/>, by id.</summary>
    Task<IReadOnlyList<LoginAuditLog>> GetSignInBatchAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int afterId, int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the tenant's audit trail entries and sign-ins in <c>[from, to)</c> up to the given ids (the ones written to an archive);
    /// returns how many of each were deleted.
    /// </summary>
    Task<(int Entries, int SignIns)> DeleteArchivedAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int maxEntryId, int maxSignInId,
        CancellationToken cancellationToken = default);

    /// <summary>A page of the tenant's entries with one of the actions (support access history).</summary>
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetByActionsPagedAsync(
        int tenantId,
        IReadOnlyCollection<string> actions,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
