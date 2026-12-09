namespace Workora.Shared.Constants.Domain;

/// <summary>Limits for attendance devices and the punches they send (FR-17.2, FR-17.7).</summary>
public static class AttendanceDeviceLimits
{
    /// <summary>Longest device name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Longest serial number.</summary>
    public const int SerialMaxLength = 100;

    /// <summary>Longest employee code in a punch, as in the employee master.</summary>
    public const int EmployeeCodeMaxLength = 50;

    /// <summary>How a device key starts: <c>wkd_</c>, then the lookup part, an underscore and the secret.</summary>
    public const string KeyStart = "wkd_";

    /// <summary>Length of the lookup part of a device key.</summary>
    public const int KeyPrefixLength = 8;

    /// <summary>Random bytes in the secret part of a device key.</summary>
    public const int KeySecretBytes = 32;

    /// <summary>Length of the stored key hash (SHA-256, hex).</summary>
    public const int KeyHashLength = 64;

    /// <summary>The request header a device sends its key in.</summary>
    public const string KeyHeader = "X-Device-Key";

    /// <summary>Most devices one company can register.</summary>
    public const int MaxDevicesPerCompany = 200;

    /// <summary>Most punches in one request.</summary>
    public const int MaxPunchesPerBatch = 1000;

    /// <summary>Oldest punch taken, in days back, so a device that was offline can catch up.</summary>
    public const int MaxPunchAgeDays = 31;

    /// <summary>How far ahead of the server clock a punch may be, for devices whose clock runs a little fast.</summary>
    public const int MaxPunchAheadMinutes = 5;

    /// <summary>Shortest gap between the first and last punch of a day for the last one to count as check-out.</summary>
    public const int MinCheckOutGapMinutes = 1;

    /// <summary>Hours after a night shift's end in which a punch still belongs to the day the shift started.</summary>
    public const int NightShiftCarryHours = 4;

    /// <summary>Largest page of the punch log.</summary>
    public const int MaxPageSize = 100;
}
