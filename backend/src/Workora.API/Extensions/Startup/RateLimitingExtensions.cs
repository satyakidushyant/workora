using System.Threading.RateLimiting;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Request rate limits.
/// </summary>
public static class RateLimitingExtensions
{
    /// <summary>
    /// Per-tenant fairness (MultiTenancy_Architecture.md §10): signed-in tenant users share one budget per tenant,
    /// platform users get one per user, anonymous callers one per IP. Runs after authentication.
    /// Sign-in attempts are also limited per client IP (a single shared bucket would let one client block sign-in for everyone).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            var tenantLimit = configuration.GetValue(ApiHostSettings.TenantPermitPerMinute, 1000);
            var platformLimit = configuration.GetValue(ApiHostSettings.PlatformUserPermitPerMinute, 300);
            var anonymousLimit = configuration.GetValue(ApiHostSettings.AnonymousPermitPerMinute, 100);
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var (key, limit) = RateLimitPartitions.For(context, tenantLimit, platformLimit, anonymousLimit);
                return PerMinute(key, limit);
            });

            var loginLimit = configuration.GetValue(ApiHostSettings.LoginPermitPerMinute, 5);
            options.AddPolicy(ApiPolicyNames.LoginRateLimit, context =>
                PerMinute(ApiHostSettings.LoginPartitionPrefix + (context.Connection.RemoteIpAddress?.ToString() ?? ApiHostSettings.UnknownClient), loginLimit));
        });
        return services;
    }

    private static RateLimitPartition<string> PerMinute(string key, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: key,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = limit,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1),
            });
}
