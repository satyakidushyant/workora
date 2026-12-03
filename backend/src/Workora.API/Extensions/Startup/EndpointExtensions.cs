using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Endpoint mapping.
/// </summary>
public static class EndpointExtensions
{
    /// <summary>
    /// Maps the controllers and the health check endpoint.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application.</returns>
    public static WebApplication MapApiEndpoints(this WebApplication app)
    {
        app.MapControllers();
        app.MapHealthChecks(ApiHostSettings.HealthPath);
        return app;
    }
}
