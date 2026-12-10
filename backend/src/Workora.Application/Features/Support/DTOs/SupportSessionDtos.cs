namespace Workora.Application.Features.Support.DTOs;

/// <summary>A one-time code for the portal, valid for 60 seconds.</summary>
public sealed record SupportHandoffDto(string Code, DateTimeOffset ExpiresAt);

/// <summary>A support session in the portal: the tokens and the organization opened.</summary>
/// <param name="AccessToken">The staff member's access token.</param>
/// <param name="RefreshToken">A new refresh token for this session only; revoked on Exit.</param>
/// <param name="ExpiresIn">Access token lifetime in seconds.</param>
/// <param name="TenantUuid">The organization.</param>
/// <param name="TenantName">The organization's name, for the banner.</param>
/// <param name="CompanyUuid">The company opened first: the organization's first active company.</param>
/// <param name="Reason">Why the organization was opened.</param>
/// <param name="AllowChanges">Whether the session may make changes.</param>
public sealed record SupportSessionDto(
    string AccessToken, string RefreshToken, int ExpiresIn, Guid TenantUuid, string TenantName, Guid? CompanyUuid, string Reason, bool AllowChanges);
