using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a refresh token for maintaining user sessions. A session is one sign-in and every token rotated from it:
/// they share <see cref="SessionUuid"/> and <see cref="SessionStartedAt"/> (FR-03.6). <c>CreatedAt</c> is when this token
/// was issued, so the newest token of a session tells when the session was last active.
/// </summary>
public class RefreshToken : TenantOptionalAuditableEntity
{
    /// <summary>
    /// The hashed token string.
    /// </summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>
    /// The ID of the user that owns this token.
    /// </summary>
    public int UserId { get; private set; }

    /// <summary>
    /// Expiration date of the refresh token.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>
    /// The IP address that requested the token.
    /// </summary>
    public string CreatedByIp { get; private set; } = null!;

    /// <summary>
    /// The user agent that requested the token.
    /// </summary>
    public string CreatedByUserAgent { get; private set; } = null!;

    /// <summary>
    /// Indicates whether the token has been revoked.
    /// </summary>
    public bool IsRevoked { get; private set; }

    /// <summary>
    /// Date when the token was revoked.
    /// </summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>
    /// The sign-in session this token belongs to; new at sign-in, carried over on every rotation.
    /// </summary>
    public Guid SessionUuid { get; private set; }

    /// <summary>
    /// When the session started (the sign-in), carried over on every rotation.
    /// </summary>
    public DateTimeOffset SessionStartedAt { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the token has expired.
    /// </summary>
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;

    /// <summary>
    /// Gets a value indicating whether the token is currently active and not revoked.
    /// </summary>
    public bool IsActiveToken => !IsRevoked && !IsExpired;

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private RefreshToken() { } // For EF Core

    /// <summary>
    /// Creates the first refresh token of a new sign-in session.
    /// </summary>
    /// <param name="userId">The ID of the user owning the token.</param>
    /// <param name="tokenHash">The hashed token string.</param>
    /// <param name="expiresAt">The expiration date and time.</param>
    /// <param name="ipAddress">The IP address from which the token was requested.</param>
    /// <param name="userAgent">The user agent from which the token was requested.</param>
    /// <returns>A new RefreshToken entity.</returns>
    public static RefreshToken Create(int userId, string tokenHash, DateTimeOffset expiresAt, string ipAddress, string userAgent)
    {
        return new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedByIp = ipAddress,
            CreatedByUserAgent = userAgent,
            SessionUuid = Guid.NewGuid(),
            SessionStartedAt = DateTimeOffset.UtcNow
        };
    }

    /// <summary>
    /// Revokes this token and returns the next token of the same session (refresh and company switch).
    /// </summary>
    /// <param name="tokenHash">The hashed value of the new token.</param>
    /// <param name="expiresAt">The new token's expiry.</param>
    /// <param name="ipAddress">The IP address from which the new token was requested.</param>
    /// <param name="userAgent">The user agent from which the new token was requested.</param>
    /// <returns>The new refresh token, in the same session as this one.</returns>
    public RefreshToken Rotate(string tokenHash, DateTimeOffset expiresAt, string ipAddress, string userAgent)
    {
        Revoke();
        return new RefreshToken
        {
            UserId = UserId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedByIp = ipAddress,
            CreatedByUserAgent = userAgent,
            SessionUuid = SessionUuid,
            SessionStartedAt = SessionStartedAt
        };
    }

    /// <summary>
    /// Revokes the refresh token.
    /// </summary>
    public void Revoke()
    {
        IsRevoked = true;
        RevokedAt = DateTimeOffset.UtcNow;
    }
}
