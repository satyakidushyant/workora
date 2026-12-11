using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Services;

/// <summary>
/// Tells whether a sign-in session (FR-03.6) still has an active refresh token, for the check on every request.
/// Reads through its own <see cref="AppDbContext"/> in the system scope (like <see cref="TenantSnapshotProvider"/>) and
/// caches the answer for <see cref="SessionLimits.StateCacheSeconds"/>; <c>SessionStateCacheInterceptor</c> drops the
/// entry when a token of the session is revoked, so a sign-out ends the access token at once.
/// </summary>
public sealed class SessionStateProvider : ISessionStateProvider
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(SessionLimits.StateCacheSeconds);

    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ICacheService _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionStateProvider"/> class.
    /// </summary>
    /// <param name="options">The database context options.</param>
    /// <param name="cache">The cache.</param>
    public SessionStateProvider(DbContextOptions<AppDbContext> options, ICacheService cache)
    {
        _options = options;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<bool> IsActiveAsync(Guid sessionUuid, CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<bool?>(CacheKey(sessionUuid), cancellationToken);
        if (cached is { } known)
        {
            return known;
        }

        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);
        var now = DateTimeOffset.UtcNow;
        var active = await db.RefreshTokens
            .AsNoTracking()
            .AnyAsync(rt => rt.SessionUuid == sessionUuid && !rt.IsRevoked && rt.ExpiresAt > now, cancellationToken);

        await _cache.SetAsync<bool?>(CacheKey(sessionUuid), active, CacheDuration, cancellationToken);
        return active;
    }

    /// <inheritdoc />
    public Task InvalidateAsync(Guid sessionUuid, CancellationToken cancellationToken = default) =>
        _cache.RemoveAsync(CacheKey(sessionUuid), cancellationToken);

    /// <summary>Gets the cache key of a session's state (a platform key, shared by all tenants).</summary>
    /// <param name="sessionUuid">The session.</param>
    /// <returns>The cache key.</returns>
    public static string CacheKey(Guid sessionUuid) => $"p:session:{sessionUuid:N}";
}
