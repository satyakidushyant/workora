namespace Workora.Application.Common.Exceptions;

/// <summary>
/// The request clashes with another one or with a newer version of the record; the API answers 409 Conflict with
/// <see cref="ErrorCode"/>.
/// </summary>
public class ConflictException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ConflictException"/> class.</summary>
    public ConflictException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    /// <summary>Gets the machine-readable error code.</summary>
    public string ErrorCode { get; }
}
