namespace Workora.Shared.Constants.Domain;

/// <summary>Lengths, windows and thresholds for field visits and location pings.</summary>
public static class FieldLimits
{
    /// <summary>Longest client name.</summary>
    public const int ClientNameMaxLength = 150;

    /// <summary>Longest visit purpose.</summary>
    public const int PurposeMaxLength = 250;

    /// <summary>Longest address.</summary>
    public const int AddressMaxLength = 300;

    /// <summary>Longest meeting notes.</summary>
    public const int NotesMaxLength = 1000;

    /// <summary>Most pings sent in one call (a phone catching up after being offline).</summary>
    public const int MaxPingBatch = 100;

    /// <summary>Pings older than this are not stored.</summary>
    public const int MaxPingAgeHours = 24;

    /// <summary>Pings stamped further ahead of the server's clock than this are not stored.</summary>
    public const int MaxClockAheadMinutes = 5;

    /// <summary>Points less accurate than this (metres) are left out of the route.</summary>
    public const double MaxAccuracyMeters = 200;

    /// <summary>A hop faster than this (km/h) is a bad fix and is left out of the route.</summary>
    public const double MaxSpeedKmh = 150;

    /// <summary>Hops shorter than this (km) are GPS jitter; the route waits until the person really moves.</summary>
    public const double MinHopKm = 0.025;

    /// <summary>Someone seen within this many minutes counts as online.</summary>
    public const int OnlineWithinMinutes = 15;

    /// <summary>Workora's days run on India time.</summary>
    public const double UtcOffsetHours = 5.5;

    /// <summary>Longest date range for the visit list.</summary>
    public const int MaxRangeDays = 92;

    /// <summary>Largest page of visits.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Kilometres are kept to two decimals.</summary>
    public const int KmDecimals = 2;
}
