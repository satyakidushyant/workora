using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Middleware;

/// <summary>
/// Middleware to automatically append security headers to every HTTP response.
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityHeadersMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityHeadersMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next request delegate in the pipeline.</param>
    /// <param name="logger">The logger instance.</param>
    public SecurityHeadersMiddleware(RequestDelegate next, ILogger<SecurityHeadersMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware to append security headers.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            context.Response.OnStarting(() =>
            {
                if (!context.Response.Headers.ContainsKey(SecurityHeaders.FrameOptions))
                {
                    context.Response.Headers.Append(SecurityHeaders.FrameOptions, SecurityHeaders.FrameOptionsValue);
                }
                if (!context.Response.Headers.ContainsKey(SecurityHeaders.ContentTypeOptions))
                {
                    context.Response.Headers.Append(SecurityHeaders.ContentTypeOptions, SecurityHeaders.ContentTypeOptionsValue);
                }
                if (!context.Response.Headers.ContainsKey(SecurityHeaders.XssProtection))
                {
                    context.Response.Headers.Append(SecurityHeaders.XssProtection, SecurityHeaders.XssProtectionValue);
                }
                if (!context.Response.Headers.ContainsKey(SecurityHeaders.ReferrerPolicy))
                {
                    context.Response.Headers.Append(SecurityHeaders.ReferrerPolicy, SecurityHeaders.ReferrerPolicyValue);
                }

                return Task.CompletedTask;
            });

            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, CommonLogMessages.ErrorOccurredWhileAppendingSecurityHeaders);
            throw;
        }
    }
}
