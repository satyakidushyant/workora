using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Health checks.
/// </summary>
public static class HealthCheckExtensions
{
    /// <summary>
    /// Registers health checks, including the PostgreSQL connection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddHealthMonitoring(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString(ApiHostSettings.DefaultConnection)!);
        return services;
    }
}
