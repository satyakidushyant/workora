namespace Workora.Shared.Constants.Domain;

/// <summary>Limits for Workora staff accounts (FR-04.9).</summary>
public static class PlatformUserLimits
{
    /// <summary>Longest first or last name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Longest email address.</summary>
    public const int EmailMaxLength = 256;

    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>How long an invitation link works.</summary>
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);
}
