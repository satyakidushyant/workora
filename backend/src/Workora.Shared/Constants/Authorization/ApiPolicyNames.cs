namespace Workora.Shared.Constants.Authorization;

/// <summary>
/// Names of the API's rate-limit and CORS policies.
/// </summary>
public static class ApiPolicyNames
{
    /// <summary>Rate-limit policy for sign-in attempts (per client IP).</summary>
    public const string LoginRateLimit = "LoginPolicy";

    /// <summary>CORS policy for the Workora web front ends.</summary>
    public const string WorkoraUiCors = "AllowWorkoraUI";
}
