using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Infrastructure.Caching;

/// <summary>
/// Scoped <see cref="ICacheService"/> that keeps tenants apart (MultiTenancy_Architecture.md §10).
/// Keys starting with <c>p:</c> are platform keys and pass through unchanged. Every other key is a tenant key and is
/// stored as <c>t:{tenantUuid}:{key}</c>; using one without a tenant in scope throws, so a tenant value can never be
/// read or written from platform scope by mistake.
/// </summary>
public sealed class TenantAwareCacheService : ICacheService
{
    /// <summary>Prefix of platform keys, which are not tenant-scoped.</summary>
    public const string PlatformPrefix = "p:";

    private readonly ICacheService _inner;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantAwareCacheService"/> class.
    /// </summary>
    /// <param name="inner">The underlying (memory or Redis) cache.</param>
    /// <param name="tenantContext">The tenant context of the current scope.</param>
    public TenantAwareCacheService(ICacheService inner, ITenantContext tenantContext)
    {
        _inner = inner;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) => _inner.GetAsync<T>(Scope(key), cancellationToken);

    /// <inheritdoc />
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) =>
        _inner.SetAsync(Scope(key), value, expiration, cancellationToken);

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) => _inner.RemoveAsync(Scope(key), cancellationToken);

    /// <summary>Returns the physical key for <paramref name="key"/> in the current scope.</summary>
    /// <param name="key">The logical key.</param>
    /// <returns>The stored key.</returns>
    public string Scope(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (key.StartsWith(PlatformPrefix, StringComparison.Ordinal))
        {
            return key;
        }

        if (_tenantContext.TenantUuid is not { } tenantUuid)
        {
            throw new InvalidOperationException(
                string.Format(TenancyMessages.CacheKeyIsTenantKeyButFormat, key, PlatformPrefix));
        }

        return $"t:{tenantUuid:N}:{key}";
    }
}
