using Workora.Application.Common.Security;
using Workora.Infrastructure.Authentication;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Binds configuration sections to options classes.
/// </summary>
public static class ConfigurationSettingsExtensions
{
    /// <summary>
    /// Binds <see cref="JwtSettings"/> so infrastructure services can read it through <c>IOptions&lt;JwtSettings&gt;</c>,
    /// and <see cref="ClientInfoSettings"/> (trusted proxies) for the caller's address and browser.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddConfigurationSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(ApiHostSettings.JwtSection));
        services.Configure<ClientInfoSettings>(configuration.GetSection(ClientInfoHeaders.SectionName));
        return services;
    }
}
