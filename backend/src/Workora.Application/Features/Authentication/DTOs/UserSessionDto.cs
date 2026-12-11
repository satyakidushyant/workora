using Workora.Application.Features.Authentication.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>
/// One of the signed-in user's active sessions (FR-03.6): a sign-in on one device and the refresh tokens rotated from it.
/// The first four properties keep their earlier JSON names.
/// </summary>
/// <param name="Id">The session's uuid; pass it to <c>DELETE api/v1/auth/sessions/{uuid}</c>.</param>
/// <param name="CreatedByIp">The IP address the session was last refreshed from.</param>
/// <param name="CreatedByUserAgent">The user agent the session was last refreshed from.</param>
/// <param name="ExpiresAt">When the session ends unless it is used again.</param>
/// <param name="Device">A short readable device name, such as "Chrome on Windows".</param>
/// <param name="SignedInAt">When the person signed in on this device.</param>
/// <param name="LastActiveAt">When the session last got new tokens.</param>
/// <param name="IsCurrent">Whether this is the session of the request (this device).</param>
public record UserSessionDto(
    Guid Id,
    string CreatedByIp,
    string CreatedByUserAgent,
    DateTimeOffset ExpiresAt,
    string Device,
    DateTimeOffset SignedInAt,
    DateTimeOffset LastActiveAt,
    bool IsCurrent)
{
    /// <summary>Maps a session from its newest active refresh token.</summary>
    /// <param name="latest">The session's newest active token.</param>
    /// <param name="currentSessionId">The session of the request, if the access token has one.</param>
    /// <returns>The session DTO.</returns>
    public static UserSessionDto From(RefreshToken latest, Guid? currentSessionId) => new(
        latest.SessionUuid,
        latest.CreatedByIp,
        latest.CreatedByUserAgent,
        latest.ExpiresAt,
        DeviceDescription.Describe(latest.CreatedByUserAgent),
        latest.SessionStartedAt,
        latest.CreatedAt,
        latest.SessionUuid == currentSessionId);
}
