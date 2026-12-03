using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using Workora.Application.Common.Exceptions;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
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
        context.Response.ContentType = "application/json";
        
        var response = ApiResponse<object>.Fail(exception.Message ?? ResponseMessage.UnexpectedError.GetDescription());

        switch (exception)
        {
            case ValidationException ex:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = ApiResponse<object>.Fail(ResponseMessage.ValidationFailed.GetDescription(), ex.Errors);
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
                    _logger.LogError(ex, "Tenancy violation {ErrorCode}: {Message}", ex.ErrorCode, ex.Message);
                }
                else
                {
                    _logger.LogWarning("Tenancy access denied {ErrorCode}: {Message}", ex.ErrorCode, ex.Message);
                }
                break;
            case ForbiddenException ex:
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            case DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation } }:
                // Deleting a record that other records still point to (e.g. a department with employees).
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = "This record is still in use by other records. Remove or reassign those first.", ErrorCode = "RECORD_IN_USE" };
                _logger.LogWarning("Write refused by a foreign key: {Constraint}", (exception.InnerException as PostgresException)?.ConstraintName);
                break;
            case DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = new ApiResponse<object> { IsSuccess = false, Message = "A record with the same code or name already exists.", ErrorCode = "DUPLICATE_RECORD" };
                _logger.LogWarning("Write refused by a unique index: {Constraint}", (exception.InnerException as PostgresException)?.ConstraintName);
                break;
            case ArgumentException ex:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = ApiResponse<object>.Fail(ex.Message);
                break;
            default:
                var fullMessage = exception.InnerException != null ? $"{exception.Message} ---> {exception.InnerException.Message}" : exception.Message;
                _logger.LogError(exception, "Unhandled exception occurred: {Message}", fullMessage);
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response = ApiResponse<object>.Fail(fullMessage ?? ResponseMessage.UnexpectedError.GetDescription());
                break;
        }

        var result = JsonSerializer.Serialize(response, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return context.Response.WriteAsync(result);
    }
}
