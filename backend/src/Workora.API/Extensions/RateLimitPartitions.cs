using System.Security.Claims;
using Workora.Shared.Constants.Authorization;

namespace Workora.API.Extensions;

/// <summary>
/// Chooses the rate-limit partition of a request (MultiTenancy_Architecture.md §10).
/// </summary>
public static class RateLimitPartitions
{
    /// <summary>
    /// Returns the partition key and permit limit: <c>t:{tenantUuid}</c> for tenant users, <c>u:{userId}</c> for
    /// platform users and <c>ip:{address}</c> for anonymous callers.
    /// </summary>
    /// <param name="context">The HTTP context (after authentication).</param>
    /// <param name="tenantLimit">Requests per minute for a whole tenant.</param>
    /// <param name="platformLimit">Requests per minute for one platform user.</param>
    /// <param name="anonymousLimit">Requests per minute for one anonymous IP address.</param>
    /// <returns>The partition key and its limit.</returns>
    public static (string Key, int Limit) For(HttpContext context, int tenantLimit, int platformLimit, int anonymousLimit)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated == true)
        {
            var tenant = user.FindFirst(TenancyClaims.TenantId)?.Value;
            if (!string.IsNullOrEmpty(tenant))
            {
                return ($"t:{tenant}", tenantLimit);
            }

            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst(ClaimNames.Subject)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                return ($"u:{userId}", platformLimit);
            }
        }

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? context.Request.Headers.Host.ToString();
        return ($"ip:{ip}", anonymousLimit);
    }
}
