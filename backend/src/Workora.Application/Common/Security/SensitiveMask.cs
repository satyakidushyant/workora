namespace Workora.Application.Common.Security;

/// <summary>
/// How a sensitive value is masked.
/// </summary>
public enum SensitiveMask
{
    /// <summary>Keep only the last four characters (account numbers).</summary>
    LastFour = 1,

    /// <summary>Replace the whole value with an empty string (file links).</summary>
    Hidden = 2
}
