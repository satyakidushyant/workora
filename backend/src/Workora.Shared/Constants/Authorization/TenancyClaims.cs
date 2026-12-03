namespace Workora.Shared.Constants.Authorization;

/// <summary>
/// JWT claim names used for tenancy.
/// </summary>
public static class TenancyClaims
{
    public const string TenantId = "tid";
    public const string CompanyId = "cid";
    public const string UserType = "utype";
    public const string UserTypePlatform = "platform";
    public const string UserTypeTenant = "tenant";

    /// <summary>The user's security version when the token was issued.</summary>
    public const string SecurityVersion = "sv";
}
