using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Common.Behaviors;

/// <summary>
/// Pipeline behavior for logging MediatR requests and handling exceptions.
/// </summary>
/// <typeparam name="TRequest">The type of the request.</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Handles the request, logging its start, completion, and any exceptions.
    /// </summary>
    /// <param name="request">The incoming request.</param>
    /// <param name="next">The next delegate in the pipeline.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The response.</returns>
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        _logger.LogInformation(CommonLogMessages.HandlingRequest, requestName);

        try
        {
            var response = await next();
            _logger.LogInformation(CommonLogMessages.HandledRequest, requestName);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, CommonLogMessages.ErrorOccurredWhileHandlingRequest, requestName);
            throw;
        }
    }
}
