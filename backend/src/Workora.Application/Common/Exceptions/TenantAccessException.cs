namespace Workora.Application.Common.Exceptions;

/// <summary>
/// Raised for tenancy failures. Carries the HTTP status and a machine-readable error code
/// (see <see cref="Workora.Application.Common.Tenancy.TenancyErrorCodes"/>).
/// </summary>
public class TenantAccessException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TenantAccessException"/> class.
    /// </summary>
    /// <param name="statusCode">HTTP status code to return.</param>
    /// <param name="errorCode">Machine-readable error code.</param>
    /// <param name="message">User-facing message.</param>
    public TenantAccessException(int statusCode, string errorCode, string message) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }

    /// <summary>Gets the HTTP status code.</summary>
    public int StatusCode { get; }

    /// <summary>Gets the error code.</summary>
    public string ErrorCode { get; }
}
