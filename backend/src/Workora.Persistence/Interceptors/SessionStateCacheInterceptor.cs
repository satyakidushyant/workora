using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Persistence.Services;

namespace Workora.Persistence.Interceptors;

/// <summary>
/// Drops the cached state of every session (FR-03.6) whose refresh token was revoked in the save, so signing out a
/// session, logout, logout-all and rotation are seen by the next request's session check, not after the cache expires.
/// </summary>
public sealed class SessionStateCacheInterceptor : SaveChangesInterceptor
{
    private readonly ICacheService _cache;
    private readonly List<Guid> _pending = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionStateCacheInterceptor"/> class.
    /// </summary>
    /// <param name="cache">The cache.</param>
    public SessionStateCacheInterceptor(ICacheService cache)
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

        foreach (var entry in context.ChangeTracker.Entries<RefreshToken>())
        {
            if (entry.State == EntityState.Deleted ||
                (entry.State == EntityState.Modified && entry.Property(t => t.IsRevoked).IsModified))
            {
                _pending.Add(entry.Entity.SessionUuid);
            }
        }
    }

    private async Task FlushAsync(CancellationToken cancellationToken)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var sessions = _pending.Distinct().ToList();
        _pending.Clear();
        foreach (var session in sessions)
        {
            await _cache.RemoveAsync(SessionStateProvider.CacheKey(session), cancellationToken);
        }
    }
}
