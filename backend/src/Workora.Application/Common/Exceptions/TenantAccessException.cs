using Workora.Application.Common.Tenancy;

namespace Workora.Application.Common.Exceptions;

/// <summary>
/// Raised for tenancy failures. Carries the HTTP status and a machine-readable error code
/// (see <see cref="TenancyErrorCodes"/>).
/// </summary>
public class TenantAccessException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TenantAccessException"/> class.
    /// </summary>
    /// <param name="statusCode">HTTP status code to return.</param>
    /// <param name="errorCode">Machine-readable error code.</param>
    /// <param name="message">User-facing message.</param>
    /// <param name="details">Optional machine-readable details returned as the response data.</param>
    public TenantAccessException(int statusCode, string errorCode, string message, object? details = null) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Details = details;
    }

    /// <summary>Gets optional details returned as the response <c>data</c> (for example seat counts).</summary>
    public object? Details { get; }

    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; }

    /// <summary>Gets the error code.</summary>
    public string ErrorCode { get; }
}
