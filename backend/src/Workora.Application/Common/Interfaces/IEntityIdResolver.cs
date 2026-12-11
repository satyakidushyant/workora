using Workora.Domain.Common;

namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Turns the uuids the API receives into the internal integer ids, and back (FR-AC.17, FR-04.10). Only uuids leave the API;
/// handlers and validators use this to reach the int keys the database works with. Lookups go through the same tenant and
/// company query filters (and row-level security) as every other read, so a uuid from another organization or a company the
/// caller may not open is simply "not found". Results are cached for the request, so a validator's check and the handler's
/// lookup cost one query.
/// </summary>
public interface IEntityIdResolver
{
    /// <summary>
    /// Finds the internal id of the <typeparamref name="TEntity"/> with the given uuid, or null when there is none the caller can see.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="uuid">The public uuid.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id, or null.</returns>
    Task<int?> FindIdAsync<TEntity>(Guid uuid, CancellationToken cancellationToken = default) where TEntity : BaseEntity;

    /// <summary>
    /// Finds the internal ids of several <typeparamref name="TEntity"/> records in one query. Uuids the caller cannot see are
    /// left out of the result.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="uuids">The public uuids.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id of each uuid that was found.</returns>
    Task<IReadOnlyDictionary<Guid, int>> FindIdsAsync<TEntity>(IEnumerable<Guid> uuids, CancellationToken cancellationToken = default) where TEntity : BaseEntity;

    /// <summary>
    /// Finds the uuids of several <typeparamref name="TEntity"/> records by internal id in one query, for responses built from
    /// rows that only carry the int key. Prefer selecting the related uuid in the query itself; use this when that is not possible.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The internal ids.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The uuid of each id that was found.</returns>
    Task<IReadOnlyDictionary<int, Guid>> FindUuidsAsync<TEntity>(IEnumerable<int> ids, CancellationToken cancellationToken = default) where TEntity : BaseEntity;
}
