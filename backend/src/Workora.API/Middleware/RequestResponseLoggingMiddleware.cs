using System.Diagnostics;
using System.Text;
using Workora.Application.Common.Logging;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Middleware;

/// <summary>
/// Middleware to log HTTP request paths, methods, status codes, execution durations, and payloads; payloads pass
/// through <see cref="HttpLogBodyRedactor"/> so tokens, links with tokens, passwords and file bytes never reach the log.
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestResponseLoggingMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next request delegate in the pipeline.</param>
    /// <param name="logger">The logger instance.</param>
    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware to log the request and response.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();

        try
        {
            var requestBody = await ReadRequestBodyAsync(context.Request);

            _logger.LogInformation(CommonLogMessages.HTTPRequestBody,
                context.Request.Method, context.Request.Path, requestBody);

            context.Response.Body = responseBody;

            await _next(context);

            stopwatch.Stop();

            var responseBodyText = await ReadResponseBodyAsync(context.Request.Path.Value, context.Response);

            _logger.LogInformation(
                CommonLogMessages.HTTPResponseRespondedInMsBody,
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                responseBodyText);

            await responseBody.CopyToAsync(originalBodyStream);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, CommonLogMessages.ErrorOccurredDuringRequestResponseLogging);
            throw; // Re-throw to allow GlobalExceptionMiddleware to handle it
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    /// <summary>
    /// Reads the request body for logging, with secrets masked; files and form uploads are not read.
    /// </summary>
    /// <param name="request">The HTTP request.</param>
    /// <returns>The request body, safe to log.</returns>
    private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
    {
        var path = request.Path.Value;
        if (HttpLogBodyRedactor.IsRedactedPath(path) && request.ContentLength is not 0)
        {
            return HttpLogRedaction.RedactedBody;
        }

        if (!HttpLogBodyRedactor.IsLoggableContentType(request.ContentType))
        {
            return HttpLogBodyRedactor.DescribeOmitted(request.ContentType, request.ContentLength);
        }

        request.EnableBuffering();
        using var streamReader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await streamReader.ReadToEndAsync();
        request.Body.Position = 0;
        return HttpLogBodyRedactor.Redact(path, request.ContentType, body);
    }

    /// <summary>
    /// Reads the response body for logging, with secrets masked; files are described, not decoded.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <param name="response">The HTTP response.</param>
    /// <returns>The response body, safe to log.</returns>
    private static async Task<string> ReadResponseBodyAsync(string? path, HttpResponse response)
    {
        response.Body.Seek(0, SeekOrigin.Begin);
        if (!HttpLogBodyRedactor.IsLoggableContentType(response.ContentType))
        {
            return HttpLogBodyRedactor.DescribeOmitted(response.ContentType, response.Body.Length);
        }

        using var streamReader = new StreamReader(response.Body, Encoding.UTF8, leaveOpen: true);
        var body = await streamReader.ReadToEndAsync();
        response.Body.Seek(0, SeekOrigin.Begin);
        return HttpLogBodyRedactor.Redact(path, response.ContentType, body);
    }
}
