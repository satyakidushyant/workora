namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>The result of signing out one or more of the user's own sessions (FR-03.6).</summary>
/// <param name="Sessions">How many sessions were signed out.</param>
/// <param name="CurrentSessionSignedOut">Whether the session of the request was one of them (this device must sign in again).</param>
public record SignedOutSessionsDto(int Sessions, bool CurrentSessionSignedOut);
