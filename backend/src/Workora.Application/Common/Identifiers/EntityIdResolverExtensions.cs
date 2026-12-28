using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;

namespace Workora.Application.Common.Identifiers;

/// <summary>
/// The everyday uses of <see cref="IEntityIdResolver"/>: existence checks for validators, required lookups for handlers, and
/// filters for list queries. See "Uuids at the boundary" in <c>TechnicalDocument.md</c>.
/// </summary>
public static class EntityIdResolverExtensions
{
    /// <summary>The id a filter gets when its uuid matches nothing; no row has it, so the list comes back empty.</summary>
    public const int NoMatch = -1;

    /// <summary>
    /// Validator check: whether the uuid names a record the caller can see. Use as
    /// <c>RuleFor(x =&gt; x.BranchId).MustAsync(ids.ExistsAsync&lt;Branch&gt;).WithMessage(ReferenceMessages.BranchNotFound)</c>.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>True when found.</returns>
    public static async Task<bool> ExistsAsync<TEntity>(this IEntityIdResolver ids, Guid uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => await ids.FindIdAsync<TEntity>(uuid, cancellationToken) != null;

    /// <summary>Validator check for an optional reference: true when the uuid is left out or names a record the caller can see.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>True when null or found.</returns>
    public static async Task<bool> ExistsAsync<TEntity>(this IEntityIdResolver ids, Guid? uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => uuid == null || await ids.FindIdAsync<TEntity>(uuid.Value, cancellationToken) != null;

    /// <summary>Validator check for a list of references: true when every uuid names a record the caller can see (one query).</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuids">The uuids, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>True when null, empty or all found.</returns>
    public static async Task<bool> AllExistAsync<TEntity>(this IEntityIdResolver ids, IEnumerable<Guid>? uuids, CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var wanted = (uuids ?? []).Distinct().ToList();
        if (wanted.Count == 0)
        {
            return true;
        }

        var found = await ids.FindIdsAsync<TEntity>(wanted, cancellationToken);
        return found.Count == wanted.Count;
    }

    /// <summary>
    /// Handler lookup of a reference the validator has already checked (a cache hit). Throws <see cref="NotFoundException"/>
    /// when the record is gone.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id.</returns>
    public static async Task<int> RequireIdAsync<TEntity>(this IEntityIdResolver ids, Guid uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => await ids.FindIdAsync<TEntity>(uuid, cancellationToken) ?? throw new NotFoundException(typeof(TEntity).Name, uuid);

    /// <summary>Handler lookup of an optional reference: null stays null, otherwise as <see cref="RequireIdAsync{TEntity}(IEntityIdResolver, Guid, CancellationToken)"/>.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id, or null.</returns>
    public static async Task<int?> RequireIdAsync<TEntity>(this IEntityIdResolver ids, Guid? uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => uuid == null ? null : await ids.RequireIdAsync<TEntity>(uuid.Value, cancellationToken);

    /// <summary>
    /// Handler lookup of a list of references (one query), in the order given and without repeats. Throws
    /// <see cref="NotFoundException"/> when one is gone.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuids">The uuids, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal ids.</returns>
    public static async Task<IReadOnlyList<int>> RequireIdsAsync<TEntity>(this IEntityIdResolver ids, IEnumerable<Guid>? uuids, CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var wanted = (uuids ?? []).Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var found = await ids.FindIdsAsync<TEntity>(wanted, cancellationToken);
        var missing = wanted.FirstOrDefault(u => !found.ContainsKey(u));
        if (found.Count != wanted.Count)
        {
            throw new NotFoundException(typeof(TEntity).Name, missing);
        }

        return wanted.Select(u => found[u]).ToList();
    }

    /// <summary>
    /// Lookup for an optional uuid that is not checked by a validator (a route or query value): null stays null, otherwise the id or null.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id, or null when left out or not found.</returns>
    public static async Task<int?> FindIdAsync<TEntity>(this IEntityIdResolver ids, Guid? uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => uuid == null ? null : await ids.FindIdAsync<TEntity>(uuid.Value, cancellationToken);

    /// <summary>
    /// List-query filter (<c>?branchId=</c>, <c>?companyId=</c>, ...): null when the filter is left out, the internal id when found,
    /// and <see cref="NoMatch"/> when not, so an unknown or foreign uuid filters everything out exactly like a missing id did.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The filter uuid, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The id to filter by, or null for no filter.</returns>
    public static async Task<int?> FilterIdAsync<TEntity>(this IEntityIdResolver ids, Guid? uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => uuid == null ? null : await ids.IdOrNoMatchAsync<TEntity>(uuid.Value, cancellationToken);

    /// <summary>
    /// The internal id of a uuid a handler then loads or compares, and <see cref="NoMatch"/> when there is none the caller can see. An
    /// unknown or foreign uuid so takes the same path a missing int id took: it equals nobody's own id and loads nothing.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The internal id, or <see cref="NoMatch"/>.</returns>
    public static async Task<int> IdOrNoMatchAsync<TEntity>(this IEntityIdResolver ids, Guid uuid, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => await ids.FindIdAsync<TEntity>(uuid, cancellationToken) ?? NoMatch;

    /// <summary>
    /// The internal ids of several uuids (one query), in the order given and without repeats, with <see cref="NoMatch"/> for each one the
    /// caller cannot see, so a rule that every id must be found still fails.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuids">The uuids, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>One id per distinct uuid.</returns>
    public static async Task<List<int>> IdsOrNoMatchAsync<TEntity>(this IEntityIdResolver ids, IEnumerable<Guid>? uuids, CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        var wanted = (uuids ?? []).Distinct().ToList();
        if (wanted.Count == 0)
        {
            return [];
        }

        var found = await ids.FindIdsAsync<TEntity>(wanted, cancellationToken);
        return wanted.Select(u => found.TryGetValue(u, out var id) ? id : NoMatch).ToList();
    }

    /// <summary>
    /// The id to store for an optional reference on an edit form. Null clears it, except when the current one is a record the caller
    /// cannot see: the form was given null for it, so saving the form must not drop it.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="uuid">The uuid from the form, or null.</param>
    /// <param name="current">The id stored now, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The id to store, or null.</returns>
    public static async Task<int?> RequireIdOrKeepHiddenAsync<TEntity>(this IEntityIdResolver ids, Guid? uuid, int? current, CancellationToken cancellationToken)
        where TEntity : BaseEntity
    {
        if (uuid != null)
        {
            return await ids.RequireIdAsync<TEntity>(uuid.Value, cancellationToken);
        }

        return current is int id && (await ids.FindUuidsAsync<TEntity>([id], cancellationToken)).Count == 0 ? id : null;
    }

    /// <summary>The uuid of an internal id for a response, or null when there is none or the caller cannot see the record.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="ids">The resolver.</param>
    /// <param name="id">The internal id, or null.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The uuid, or null.</returns>
    public static async Task<Guid?> FindUuidAsync<TEntity>(this IEntityIdResolver ids, int? id, CancellationToken cancellationToken)
        where TEntity : BaseEntity
        => id is int value && (await ids.FindUuidsAsync<TEntity>([value], cancellationToken)).TryGetValue(value, out var uuid) ? uuid : null;

    /// <summary>The uuid found for an optional id, or null.</summary>
    /// <param name="uuids">The answer of <see cref="IEntityIdResolver.FindUuidsAsync{TEntity}"/>.</param>
    /// <param name="id">The internal id, or null.</param>
    /// <returns>The uuid, or null.</returns>
    public static Guid? Of(this IReadOnlyDictionary<int, Guid> uuids, int? id) =>
        id is int value && uuids.TryGetValue(value, out var uuid) ? uuid : null;
}
