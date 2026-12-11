using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Common;

namespace Workora.Persistence.Services;

/// <summary>
/// Looks uuids up through <see cref="AppDbContext"/>, so the tenant, company and soft-delete query filters (and row-level
/// security) apply. Scoped per request; answers are cached for the request in both directions.
/// </summary>
public sealed class EntityIdResolver : IEntityIdResolver
{
    private readonly AppDbContext _db;
    private readonly Dictionary<(Type Type, Guid Uuid), int?> _ids = new();
    private readonly Dictionary<(Type Type, int Id), Guid> _uuids = new();

    /// <summary>Initializes a new instance of the <see cref="EntityIdResolver"/> class.</summary>
    /// <param name="db">The database context.</param>
    public EntityIdResolver(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<int?> FindIdAsync<TEntity>(Guid uuid, CancellationToken cancellationToken = default) where TEntity : BaseEntity
    {
        if (uuid == Guid.Empty)
        {
            return null;
        }

        var key = (typeof(TEntity), uuid);
        if (_ids.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var id = await _db.Set<TEntity>().AsNoTracking()
            .Where(e => e.Uuid == uuid)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        Remember<TEntity>(uuid, id);
        return id;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, int>> FindIdsAsync<TEntity>(IEnumerable<Guid> uuids, CancellationToken cancellationToken = default)
        where TEntity : BaseEntity
    {
        var wanted = uuids.Where(u => u != Guid.Empty).Distinct().ToList();
        var missing = wanted.Where(u => !_ids.ContainsKey((typeof(TEntity), u))).ToList();
        if (missing.Count > 0)
        {
            var rows = await _db.Set<TEntity>().AsNoTracking()
                .Where(e => missing.Contains(e.Uuid))
                .Select(e => new { e.Id, e.Uuid })
                .ToListAsync(cancellationToken);
            var found = rows.ToDictionary(r => r.Uuid, r => r.Id);
            foreach (var uuid in missing)
            {
                Remember<TEntity>(uuid, found.TryGetValue(uuid, out var id) ? id : null);
            }
        }

        var result = new Dictionary<Guid, int>();
        foreach (var uuid in wanted)
        {
            if (_ids[(typeof(TEntity), uuid)] is int id)
            {
                result[uuid] = id;
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, Guid>> FindUuidsAsync<TEntity>(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        where TEntity : BaseEntity
    {
        var wanted = ids.Where(i => i > 0).Distinct().ToList();
        var missing = wanted.Where(i => !_uuids.ContainsKey((typeof(TEntity), i))).ToList();
        if (missing.Count > 0)
        {
            var rows = await _db.Set<TEntity>().AsNoTracking()
                .Where(e => missing.Contains(e.Id))
                .Select(e => new { e.Id, e.Uuid })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                Remember<TEntity>(row.Uuid, row.Id);
            }
        }

        var result = new Dictionary<int, Guid>();
        foreach (var id in wanted)
        {
            if (_uuids.TryGetValue((typeof(TEntity), id), out var uuid))
            {
                result[id] = uuid;
            }
        }

        return result;
    }

    private void Remember<TEntity>(Guid uuid, int? id)
    {
        _ids[(typeof(TEntity), uuid)] = id;
        if (id is int found)
        {
            _uuids[(typeof(TEntity), found)] = uuid;
        }
    }
}
