using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for RefreshToken entities.
/// </summary>
public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    /// <summary>
    /// Gets a refresh token by its hashed value.
    /// </summary>
    /// <param name="tokenHash">The hashed token string.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The refresh token if found; otherwise, null.</returns>
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes all active refresh tokens for a specific user.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RevokeAllForUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all active (not revoked, not expired) refresh tokens of a user, read-only.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of active refresh tokens.</returns>
    Task<IReadOnlyList<RefreshToken>> GetActiveSessionsByUserIdAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the active refresh tokens of one of the user's sessions, tracked so they can be revoked.
    /// A session of another user gives an empty list.
    /// </summary>
    /// <param name="userId">The ID of the user who owns the session.</param>
    /// <param name="sessionUuid">The session.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The session's active tokens (usually one).</returns>
    Task<IReadOnlyList<RefreshToken>> GetActiveBySessionAsync(int userId, Guid sessionUuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all active refresh tokens of a user, tracked so they can be revoked.
    /// </summary>
    /// <param name="userId">The ID of the user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The user's active tokens.</returns>
    Task<IReadOnlyList<RefreshToken>> GetActiveTrackedByUserIdAsync(int userId, CancellationToken cancellationToken = default);
}
