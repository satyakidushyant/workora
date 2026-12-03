namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Records platform support access to a tenant in the tenant's audit log (MultiTenancy_Architecture.md MT-P-01).
/// One <c>SupportAccess</c> row per platform user and tenant every 30 minutes, plus a <c>SupportWrite</c> row
/// for every write request.
/// </summary>
public interface ISupportAccessAuditor
{
    /// <summary>Records one support-mode request.</summary>
    Task RecordAsync(SupportAccessEntry entry, CancellationToken cancellationToken = default);
}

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
