namespace Workora.Shared.Constants.Domain;

/// <summary>Thresholds of the platform dashboard's delivery health (FR-AC.11).</summary>
public static class PlatformMetricsLimits
{
    /// <summary>Failed emails and text messages are counted over this window.</summary>
    public static readonly TimeSpan FailureWindow = TimeSpan.FromDays(7);

    /// <summary>An email waiting longer than this many minutes counts as stuck.</summary>
    public const int StuckEmailMinutes = 15;
}
