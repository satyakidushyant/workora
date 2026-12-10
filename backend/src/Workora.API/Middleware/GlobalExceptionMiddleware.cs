using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Workora.Application.Common.Exceptions;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.API.Middleware;

/// <summary>
/// Middleware to handle exceptions globally and return standardized API responses.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="GlobalExceptionMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next request delegate in the pipeline.</param>
    /// <param name="logger">The logger instance.</param>
    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    /// <summary>
    /// Handles the exception and formats the response as a standard API response.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <param name="exception">The caught exception.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = ContentTypes.Json;

        var response = ApiResponse<object>.Fail(exception.Message ?? CommonMessages.UnexpectedError);

        switch (exception)
        {
            case ValidationException ex:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = ApiResponse<object>.Fail(CommonMessages.ValidationFailed, ex.Errors);
                break;
            case UnauthorizedException ex:
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            case NotFoundException ex:
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            case TenantAccessException ex:
                context.Response.StatusCode = ex.StatusCode;
                response = new ApiResponse<object> { IsSuccess = false, Message = ex.Message, ErrorCode = ex.ErrorCode, Data = ex.Details };
                if (ex.StatusCode >= 500)
                {
                    _logger.LogError(ex, CommonLogMessages.TenancyViolation, ex.ErrorCode, ex.Message);
                }
                else
                {
                    _logger.LogWarning(CommonLogMessages.TenancyAccessDenied, ex.ErrorCode, ex.Message);
                }
                break;
            case ConflictException ex:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = ex.Message, ErrorCode = ex.ErrorCode };
                break;
            case ForbiddenException ex:
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            case DbUpdateConcurrencyException:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = CommonMessages.RecordChangedBySomeoneElse, ErrorCode = ErrorCodes.RecordChanged };
                break;
            case DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation } }:
                // Deleting a record that other records still point to (e.g. a department with employees).
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = CommonMessages.ThisRecordIsStillInUse, ErrorCode = ErrorCodes.RecordInUse };
                _logger.LogWarning(CommonLogMessages.WriteRefusedByForeignKey, (exception.InnerException as PostgresException)?.ConstraintName);
                break;
            case DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = CommonMessages.RecordWithSameCodeOrName, ErrorCode = ErrorCodes.DuplicateRecord };
                _logger.LogWarning(CommonLogMessages.WriteRefusedByUniqueIndex, (exception.InnerException as PostgresException)?.ConstraintName);
                break;
            case ArgumentException ex:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            default:
                var fullMessage = exception.InnerException != null ? $"{exception.Message} ---> {exception.InnerException.Message}" : exception.Message;
                _logger.LogError(exception, CommonLogMessages.UnhandledExceptionOccurred, fullMessage);
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response = ApiResponse<object>.Fail(fullMessage ?? CommonMessages.UnexpectedError);
                break;
        }

        var result = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return context.Response.WriteAsync(result);
    }
}
