using Workora.API.Middleware;
using Workora.Shared.Constants.Authorization;

namespace Workora.API.Extensions.Startup;

/// <summary>
/// The HTTP request pipeline.
/// </summary>
public static class MiddlewarePipelineExtensions
{
    /// <summary>
    /// Adds the middleware in this exact order: Swagger (development), exception handling, request logging, security headers,
    /// HTTPS redirection, CORS, authentication, rate limiting, user context, tenant resolution, authorization.
    /// </summary>
    /// <param name="app">The web application.</param>
    /// <returns>The same application.</returns>
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseSwaggerDocumentation();

        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseMiddleware<RequestResponseLoggingMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();

        app.UseHttpsRedirection();

        app.UseCors(ApiPolicyNames.WorkoraUiCors);
        app.UseMiddleware<DeprecationMiddleware>();

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseMiddleware<UserContextMiddleware>();
        app.UseMiddleware<TenantResolutionMiddleware>();
        app.UseAuthorization();
        return app;
    }
}
