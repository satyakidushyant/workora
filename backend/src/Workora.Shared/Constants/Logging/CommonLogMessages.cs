namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for shared request handling.</summary>
public static class CommonLogMessages
{
    public const string TenancyViolation = "Tenancy violation {ErrorCode}: {Message}";
    public const string TenancyAccessDenied = "Tenancy access denied {ErrorCode}: {Message}";
    public const string WriteRefusedByForeignKey = "Write refused by a foreign key: {Constraint}";
    public const string WriteRefusedByUniqueIndex = "Write refused by a unique index: {Constraint}";
    public const string UnhandledExceptionOccurred = "Unhandled exception occurred: {Message}";
    public const string HTTPRequestBody = "HTTP Request: {Method} {Path} | Body: {Body}";
    public const string HTTPResponseRespondedInMsBody = "HTTP Response: {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms | Body: {Body}";
    public const string ErrorOccurredDuringRequestResponseLogging = "An error occurred during request/response logging.";
    public const string ErrorOccurredWhileAppendingSecurityHeaders = "An error occurred while appending security headers.";
    public const string ErrorOccurredWhilePushingUserContextProperties = "An error occurred while pushing UserContext properties.";
    public const string HandlingRequest = "Handling request: {RequestName}";
    public const string HandledRequest = "Handled request: {RequestName}";
    public const string ErrorOccurredWhileHandlingRequest = "An error occurred while handling request: {RequestName}";
}
