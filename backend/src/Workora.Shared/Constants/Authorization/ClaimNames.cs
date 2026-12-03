namespace Workora.Shared.Constants.Authorization;

/// <summary>JWT claim types used besides the standard <c>ClaimTypes</c>.</summary>
public static class ClaimNames
{
    /// <summary>User identifier (JWT <c>sub</c>).</summary>
    public const string Subject = "sub";

    /// <summary>Role claim in its short JWT form.</summary>
    public const string Role = "role";

    /// <summary>One permission code per claim.</summary>
    public const string Permission = "permission";

    /// <summary>Legacy plural permission claim, still accepted.</summary>
    public const string Permissions = "permissions";
}
