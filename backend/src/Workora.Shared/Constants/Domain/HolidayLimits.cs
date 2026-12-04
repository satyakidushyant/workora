namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the holiday calendar and the weekly days off.
/// </summary>
public static class HolidayLimits
{
    /// <summary>Longest holiday name.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Longest note on a holiday.</summary>
    public const int DescriptionMaxLength = 500;

    /// <summary>Earliest year a holiday may be in.</summary>
    public const int MinYear = 2000;

    /// <summary>Latest year a holiday may be in.</summary>
    public const int MaxYear = 2100;

    /// <summary>Most holidays in one import.</summary>
    public const int MaxImport = 100;

    /// <summary>Most weekly days off.</summary>
    public const int MaxWeeklyOffDays = 6;

    /// <summary>Company setting holding the weekly days off, for example "Sunday" or "Sunday,AlternateSaturday".</summary>
    public const string WeeklyOffSettingKey = "WeeklyOffPolicy";

    /// <summary>Word in the setting for the 2nd and 4th Saturday off.</summary>
    public const string AlternateSaturdayToken = "AlternateSaturday";

    /// <summary>Description stored with the setting.</summary>
    public const string WeeklyOffSettingDescription = "Weekly days off";
}
