namespace Workora.Shared.Constants.Domain;

/// <summary>Limits for QR points: gate screens that show a changing code employees scan to check in and out (FR-17.6).</summary>
public static class QrPointLimits
{
    /// <summary>Shortest point name.</summary>
    public const int NameMinLength = 2;

    /// <summary>Longest point name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Most QR points one company can have.</summary>
    public const int MaxPointsPerCompany = 200;

    /// <summary>How a display key starts: <c>wkq_</c>, then the lookup part, an underscore and the secret.</summary>
    public const string KeyStart = "wkq_";

    /// <summary>Length of the lookup part of a display key.</summary>
    public const int KeyPrefixLength = 8;

    /// <summary>Random bytes in the secret part of a display key.</summary>
    public const int KeySecretBytes = 32;

    /// <summary>Length of the stored key hash (SHA-256, hex).</summary>
    public const int KeyHashLength = 64;

    /// <summary>The request header the gate screen sends its display key in.</summary>
    public const string KeyHeader = "X-QR-Point-Key";

    /// <summary>Seconds one code is shown before the next one replaces it.</summary>
    public const int WindowSeconds = 30;

    /// <summary>
    /// Earlier windows whose code is still taken, for a scan that reaches the server just after the screen changed. With 1, a code
    /// works for 30 to 60 seconds. A code from a later window than the server's is always refused.
    /// </summary>
    public const int AcceptedPastWindows = 1;

    /// <summary>A scan less than this many minutes after the employee's last punch of the day changes nothing (a double scan).</summary>
    public const int MinPunchGapMinutes = 2;

    /// <summary>Bytes of the HMAC-SHA256 kept in a code.</summary>
    public const int MacBytes = 16;

    /// <summary>Most digits of the window number in a code.</summary>
    public const int MaxWindowDigits = 12;

    /// <summary>Longest code taken.</summary>
    public const int CodeMaxLength = 100;

    /// <summary>Longest gap, in seconds, the gate screen is told to wait before asking for the code again.</summary>
    public const int DisplayRefreshSeconds = 10;

    /// <summary>How a time is shown in the "already checked in" answer.</summary>
    public const string PunchTimeFormat = "HH:mm";
}
