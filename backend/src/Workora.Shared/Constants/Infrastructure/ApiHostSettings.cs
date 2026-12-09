namespace Workora.Shared.Constants.Infrastructure;

/// <summary>
/// Configuration keys, endpoint paths and defaults the API host reads at start-up.
/// </summary>
public static class ApiHostSettings
{
    /// <summary>Configuration section holding the JWT settings.</summary>
    public const string JwtSection = "JwtSettings";

    /// <summary>Name of the main database connection string.</summary>
    public const string DefaultConnection = "DefaultConnection";

    /// <summary>Health check endpoint.</summary>
    public const string HealthPath = "/health";

    /// <summary>Rate-limit configuration keys.</summary>
    public const string TenantPermitPerMinute = "RateLimiting:TenantPermitPerMinute";

    /// <summary>Requests per minute for one platform user.</summary>
    public const string PlatformUserPermitPerMinute = "RateLimiting:PlatformUserPermitPerMinute";

    /// <summary>Requests per minute for one anonymous IP address.</summary>
    public const string AnonymousPermitPerMinute = "RateLimiting:AnonymousPermitPerMinute";

    /// <summary>Sign-in attempts per minute for one client IP.</summary>
    public const string LoginPermitPerMinute = "RateLimiting:LoginPermitPerMinute";

    /// <summary>Partition key prefix for sign-in attempts.</summary>
    public const string LoginPartitionPrefix = "login:";

    /// <summary>Partition key used when the client IP is not known.</summary>
    public const string UnknownClient = "unknown";

    /// <summary>Web front-end origins allowed by CORS in development.</summary>
    public static readonly string[] WorkoraUiOrigins =
    [
        "http://localhost:3000", "https://localhost:3000", "http://localhost:3001", "https://localhost:3001",
        "http://localhost:3002", "https://localhost:3002",
    ];
}
