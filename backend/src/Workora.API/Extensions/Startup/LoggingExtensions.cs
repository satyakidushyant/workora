using NLog.Web;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Logging set-up for the API host.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Replaces the default logging providers with NLog.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The same builder.</returns>
    public static WebApplicationBuilder AddNLogLogging(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Host.UseNLog();
        return builder;
    }
}
