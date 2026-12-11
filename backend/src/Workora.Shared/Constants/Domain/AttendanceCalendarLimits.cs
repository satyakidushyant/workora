namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of an employee's own attendance month calendar.</summary>
public static class AttendanceCalendarLimits
{
    /// <summary>Earliest year that can be asked for.</summary>
    public const int MinYear = 2000;

    /// <summary>Latest year that can be asked for.</summary>
    public const int MaxYear = 2100;

    /// <summary>How check-in and check-out times are shown, on the branch's clock.</summary>
    public const string TimeFormat = "HH:mm";
}
