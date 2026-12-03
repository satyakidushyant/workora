namespace Workora.Shared.Constants.Authorization;

/// <summary>Leading segment of permission codes, used to group permissions by scope.</summary>
public static class PermissionPrefixes
{
    /// <summary>Self-service permissions every signed-in user has.</summary>
    public const string Auth = "auth.";

    /// <summary>Platform administration permissions.</summary>
    public const string SuperAdmin = "superadmin.";

    /// <summary>Platform staff permissions.</summary>
    public const string Platform = "platform.";

    /// <summary>Organization-owner permissions.</summary>
    public const string Tenant = "tenant.";

    /// <summary>Organization billing permissions.</summary>
    public const string Billing = "billing.";
}
