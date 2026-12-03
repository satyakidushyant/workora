using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Persistence.Services;

namespace Workora.Persistence.Interceptors;

/// <summary>
/// Clears the cached access data of users whose security version, active flag or deleted flag changed,
/// so a raised security version (claim <c>sv</c>) ends old access tokens at once, not after the cache expires.
/// </summary>
public sealed class UserAccessCacheInterceptor : SaveChangesInterceptor
{
    private readonly ICacheService _cache;
    private readonly List<Guid> _pending = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAccessCacheInterceptor"/> class.
    /// </summary>
    public UserAccessCacheInterceptor(ICacheService cache)
    {
        _cache = cache;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await FlushAsync(cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        FlushAsync(CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    private void Collect(DbContext? context)
    {
        if (context == null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<User>())
        {
            var changed = entry.State == EntityState.Deleted ||
                          (entry.State == EntityState.Modified &&
                           (entry.Property(u => u.SecurityVersion).IsModified ||
                            entry.Property(u => u.IsActive).IsModified ||
                            entry.Property(u => u.IsDeleted).IsModified));
            if (changed)
            {
                _pending.Add(entry.Entity.Uuid);
            }
        }
    }

    private async Task FlushAsync(CancellationToken cancellationToken)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var uuids = _pending.Distinct().ToList();
        _pending.Clear();
        foreach (var uuid in uuids)
        {
            await _cache.RemoveAsync(TenantSnapshotProvider.UserAccessCacheKey(uuid), cancellationToken);
        }
    }
}
