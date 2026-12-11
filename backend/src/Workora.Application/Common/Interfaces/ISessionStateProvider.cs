namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Tells whether a sign-in session (FR-03.6) is still signed in, for the check on every request. Cached briefly;
/// the cache entry is dropped when one of the session's refresh tokens is revoked.
/// </summary>
public interface ISessionStateProvider
{
    /// <summary>Whether the session still has an active (not revoked, not expired) refresh token.</summary>
    /// <param name="sessionUuid">The session (claim <c>sid</c>).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c> while the session is signed in.</returns>
    Task<bool> IsActiveAsync(Guid sessionUuid, CancellationToken cancellationToken = default);

    /// <summary>Drops the cached state of a session.</summary>
    /// <param name="sessionUuid">The session.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the entry is removed.</returns>
    Task InvalidateAsync(Guid sessionUuid, CancellationToken cancellationToken = default);
}
