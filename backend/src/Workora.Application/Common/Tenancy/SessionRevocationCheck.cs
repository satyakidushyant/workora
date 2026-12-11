using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Refuses an access token whose sign-in session was signed out (FR-03.6), so revoking a session ends its access token
/// at once and not only its refresh token. Tokens issued before sessions had a <c>sid</c> claim pass until they expire.
/// </summary>
public static class SessionRevocationCheck
{
    /// <summary>
    /// Throws <see cref="TenantAccessException"/> (401, <see cref="TenancyErrorCodes.SessionRevoked"/>) when the token's
    /// session is no longer signed in.
    /// </summary>
    /// <param name="sessionClaim">The token's <c>sid</c> claim, or <c>null</c> when it has none.</param>
    /// <param name="sessions">The session state provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the check passed.</returns>
    public static async Task EnsureActiveAsync(string? sessionClaim, ISessionStateProvider sessions, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionClaim))
        {
            return;
        }

        if (!Guid.TryParse(sessionClaim, out var sessionUuid) || !await sessions.IsActiveAsync(sessionUuid, cancellationToken))
        {
            throw new TenantAccessException(401, TenancyErrorCodes.SessionRevoked, TenancyMessages.YourSessionHasEndedPleaseSign);
        }
    }
}
