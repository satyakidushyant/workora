namespace Workora.Application.Common.Interfaces;

/// <summary>
/// One support-mode request.
/// </summary>
/// <param name="TenantId">The tenant opened in support mode.</param>
/// <param name="UserUuid">The platform user's uuid (claim <c>sub</c>).</param>
/// <param name="UserEmail">The platform user's email.</param>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The request path.</param>
/// <param name="Reason">The <c>X-Support-Reason</c> text.</param>
/// <param name="WriteAllowed">Whether the user may write in support mode.</param>
/// <param name="IpAddress">The client IP address.</param>
/// <param name="UserAgent">The client user agent.</param>
public sealed record SupportAccessEntry(
    int TenantId,
    string? UserUuid,
    string? UserEmail,
    string Method,
    string Path,
    string Reason,
    bool WriteAllowed,
    string? IpAddress,
    string? UserAgent);
