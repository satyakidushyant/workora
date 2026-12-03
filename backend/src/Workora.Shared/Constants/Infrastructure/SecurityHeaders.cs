namespace Workora.Shared.Constants.Infrastructure;

/// <summary>Security response headers and the values the API sends.</summary>
public static class SecurityHeaders
{
    public const string FrameOptions = "X-Frame-Options";

    public const string FrameOptionsValue = "DENY";

    public const string ContentTypeOptions = "X-Content-Type-Options";

    public const string ContentTypeOptionsValue = "nosniff";

    public const string XssProtection = "X-XSS-Protection";

    public const string XssProtectionValue = "1; mode=block";

    public const string ReferrerPolicy = "Referrer-Policy";

    public const string ReferrerPolicyValue = "strict-origin-when-cross-origin";
}
