using System.Net;
using System.Text.Json;
using Workora.API.Filters;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Middleware;

/// <summary>
/// Applies <see cref="DeprecatedAttribute"/> (NFR-SEC.9): before the sunset it adds <c>Deprecation</c>, <c>Sunset</c> and
/// <c>Link</c> to every response of the endpoint, error responses included; from the sunset it answers 410 Gone. It runs
/// after CORS and before authentication, so signed-out callers are told too.
/// </summary>
public sealed class DeprecationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<DeprecationMiddleware> _logger;

    /// <summary>Initializes a new instance of the <see cref="DeprecationMiddleware"/> class.</summary>
    public DeprecationMiddleware(RequestDelegate next, IDateTimeProvider clock, ILogger<DeprecationMiddleware> logger)
    {
        _next = next;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Handles the request.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var deprecated = context.GetEndpoint()?.Metadata.GetMetadata<DeprecatedAttribute>();
        if (deprecated == null)
        {
            await _next(context);
            return;
        }

        if (deprecated.IsRetired(_clock.UtcNow))
        {
            _logger.LogWarning("Retired endpoint {Method} {Path} was called (sunset {Sunset})", context.Request.Method, context.Request.Path.Value, deprecated.Sunset);
            context.Response.StatusCode = (int)HttpStatusCode.Gone;
            context.Response.ContentType = ContentTypes.Json;
            AddLink(context.Response, deprecated);
            var body = new ApiResponse<object> { IsSuccess = false, Message = deprecated.RetiredMessage, ErrorCode = ErrorCodes.EndpointRetired };
            await context.Response.WriteAsync(JsonSerializer.Serialize(body, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            return;
        }

        _logger.LogWarning("Deprecated endpoint {Method} {Path} was called (sunset {Sunset})", context.Request.Method, context.Request.Path.Value, deprecated.Sunset);
        // Added when the response starts, so the headers are on 401s and on error responses written by the exception middleware.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Deprecation"] = deprecated.DeprecationHeader;
            context.Response.Headers["Sunset"] = deprecated.SunsetHeader;
            AddLink(context.Response, deprecated);
            return Task.CompletedTask;
        });
        await _next(context);
    }

    private static void AddLink(HttpResponse response, DeprecatedAttribute deprecated)
    {
        if (deprecated.LinkHeader != null)
        {
            response.Headers.Append("Link", deprecated.LinkHeader);
        }
    }
}
