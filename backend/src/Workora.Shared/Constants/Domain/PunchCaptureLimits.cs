namespace Workora.Shared.Constants.Domain;

/// <summary>Limits for the location and selfie taken with a web check-in or check-out (FR-17.1).</summary>
public static class PunchCaptureLimits
{
    /// <summary>Smallest branch radius, in metres.</summary>
    public const int MinRadiusMeters = 25;

    /// <summary>Largest branch radius, in metres.</summary>
    public const int MaxRadiusMeters = 5000;

    /// <summary>A location rougher than this many metres is not taken when the company records locations.</summary>
    public const int MaxAccuracyMeters = 1000;

    /// <summary>At most this much of the reported accuracy is allowed on top of the branch radius.</summary>
    public const int AccuracyAllowanceMeters = 100;

    /// <summary>Largest selfie.</summary>
    public const long SelfieMaxBytes = 5 * 1024 * 1024;

    /// <summary>Storage folder of selfies.</summary>
    public const string StorageModule = "attendance-selfies";

    /// <summary>File name endings a selfie may have.</summary>
    public static readonly IReadOnlySet<string> SelfieExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp" };
}
