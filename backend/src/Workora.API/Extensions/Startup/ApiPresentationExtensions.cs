using Workora.API.Converters;
using Workora.API.Services;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// Controllers, JSON options, the current user and CORS.
/// </summary>
public static class ApiPresentationExtensions
{
    /// <summary>
    /// Registers controllers (with the string sanitizer JSON converter), the endpoint explorer, the HTTP context accessor
    /// and the current user service.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddApiPresentation(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new StringSanitizerJsonConverter());
            });
        services.AddEndpointsApiExplorer();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IClientInfo, ClientInfo>();
        return services;
    }

    /// <summary>
    /// Allows the Workora web front-end origins (development ports) with credentials.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCorsPolicy(this IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddPolicy(ApiPolicyNames.WorkoraUiCors, policy =>
            {
                policy.WithOrigins(ApiHostSettings.WorkoraUiOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders("Deprecation", "Sunset", "Link")
                    .AllowCredentials();
            });
        });
        return services;
    }
}
