namespace Workora.Domain.Enums;

/// <summary>
/// Filters documents by their expiry date.
/// </summary>
public enum DocumentExpiryFilter
{
    /// <summary>Expires today or within the next days (FR-34.2).</summary>
    ExpiringSoon = 1,

    /// <summary>Expired before today.</summary>
    Expired = 2
}
