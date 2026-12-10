namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of support mode (FR-AC.5).</summary>
public static class SupportLimits
{
    /// <summary>Shortest support reason.</summary>
    public const int ReasonMinLength = 5;

    /// <summary>Longest support reason.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>How long a hand-over code from the admin app to the portal stays usable.</summary>
    public static readonly TimeSpan HandoffLifetime = TimeSpan.FromSeconds(60);

    /// <summary>How long a password link sent by an administrator or Workora support works.</summary>
    public static readonly TimeSpan AdminPasswordLinkLifetime = TimeSpan.FromHours(24);
}
