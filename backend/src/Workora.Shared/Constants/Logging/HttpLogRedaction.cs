namespace Workora.Shared.Constants.Logging;

/// <summary>What the request/response log keeps out of HTTP bodies: secret fields, secret paths and file bytes.</summary>
public static class HttpLogRedaction
{
    /// <summary>Stands in for a secret value inside a logged body.</summary>
    public const string Mask = "***";

    /// <summary>Stands in for a whole body that is never logged.</summary>
    public const string RedactedBody = "[REDACTED FOR SECURITY]";

    /// <summary>Stands in for an empty body.</summary>
    public const string EmptyBody = "[Empty]";

    /// <summary>Stands in for a body that is not JSON (a file, a form upload): its type and size only.</summary>
    public const string OmittedBodyFormat = "[Omitted {0} body, {1} chars]";

    /// <summary>Marks a logged body cut at <see cref="MaxBodyLength"/>.</summary>
    public const string TruncatedSuffixFormat = "...[truncated, {0} chars]";

    /// <summary>Stands in for the size of a body sent without a length (a chunked upload).</summary>
    public const string UnknownLength = "unknown";

    /// <summary>Names a body that came with no content type.</summary>
    public const string UntypedContent = "untyped";

    /// <summary>Ending of structured JSON media types such as application/problem+json.</summary>
    public const string JsonMediaTypeSuffix = "+json";

    /// <summary>The longest body text written to the log.</summary>
    public const int MaxBodyLength = 4096;

    /// <summary>Paths whose bodies, both ways, are never logged at all.</summary>
    public static readonly IReadOnlyList<string> RedactedPaths =
    [
        "/auth/login",
        "/auth/refresh-token",
        "/auth/switch-company",
        "/auth/forgot-password",
        "/auth/reset-password",
        "/auth/change-password",
        "/offer-letters/",
    ];

    /// <summary>JSON property names whose values are masked wherever they appear (case is ignored).</summary>
    public static readonly IReadOnlyList<string> SecretFields =
    [
        "token",
        "link",
        "password",
        "secret",
        "otp",
        "pin",
        "apiKey",
        "signature",
        "authorization",
        "credential",
        "credentials",
        "cookie",
        "otpCode",
        "pinCode",

        // Bank and identity numbers (NFR-DATA.2). branchCode is the IFSC of a bank account.
        "accountNumber",
        "branchCode",
        "ifsc",
        "swiftCode",
        "pan",
        "employeePan",
        "aadhaar",
        "nationalId",
        "taxId",
        "uan",
        "esicNumber",
    ];

    /// <summary>Endings of JSON property names whose values are masked (accessToken, newPassword, fileContentBase64 ...).</summary>
    public static readonly IReadOnlyList<string> SecretFieldSuffixes =
    [
        "Token",
        "Password",
        "Secret",
        "Base64",
        "ApiKey",
        "Signature",
        "Credential",
        "Credentials",
        "Otp",
    ];

    /// <summary>Query parameters whose values are masked in any URL inside a logged body (offer links, signed file links).</summary>
    public const string SecretQueryParameterPattern =
        @"(?i)([?&](?:[a-z0-9_.-]*token|sig|signature|x-amz-signature|x-amz-credential|x-goog-signature|x-goog-credential|key|secret|code|otp)=)[^&#\s""'<>]*";
}
