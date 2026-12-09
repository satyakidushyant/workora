namespace Workora.Shared.Constants.Domain;

/// <summary>Actions, lengths and limits of the audit trail.</summary>
public static class AuditLimits
{
    /// <summary>A row was added.</summary>
    public const string Created = "Created";

    /// <summary>A row was changed.</summary>
    public const string Updated = "Updated";

    /// <summary>A row was deleted or soft-deleted.</summary>
    public const string Deleted = "Deleted";

    /// <summary>A soft-deleted row was brought back.</summary>
    public const string Restored = "Restored";

    /// <summary>What a secret value is stored as.</summary>
    public const string Masked = "***";

    /// <summary>Longest value kept for one field; longer text is cut.</summary>
    public const int MaxValueLength = 500;

    /// <summary>Largest page.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Longest search text.</summary>
    public const int MaxSearchLength = 100;

    /// <summary>Most rows in one export.</summary>
    public const int MaxExportRows = 10000;

    /// <summary>Longest user agent kept.</summary>
    public const int MaxUserAgentLength = 500;

    /// <summary>Longest IP address kept.</summary>
    public const int MaxIpLength = 50;

    /// <summary>Sign-in succeeded.</summary>
    public const string SignInOk = "Signed in";

    /// <summary>Wrong password.</summary>
    public const string SignInWrongPassword = "Wrong password";

    /// <summary>No account with that email.</summary>
    public const string SignInUnknownEmail = "No account with this email";

    /// <summary>Account locked after failed attempts.</summary>
    public const string SignInLocked = "Account locked";

    /// <summary>The organization may not sign in (suspended, cancelled).</summary>
    public const string SignInBlocked = "Organization not active";

    /// <summary>The account was deactivated.</summary>
    public const string SignInDeactivated = "Account deactivated";
}
