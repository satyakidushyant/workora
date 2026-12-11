namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of the employee dashboard's people widgets (FR-AC.11).</summary>
public static class DashboardLimits
{
    /// <summary>Birthdays and work anniversaries are shown when they fall within this many days, today being the first.</summary>
    public const int PeopleWindowDays = 30;

    /// <summary>Most birthdays shown.</summary>
    public const int MaxBirthdays = 10;

    /// <summary>Most work anniversaries shown.</summary>
    public const int MaxAnniversaries = 10;

    /// <summary>Most upcoming holidays shown.</summary>
    public const int MaxHolidays = 5;

    /// <summary>Most colleagues shown as out today.</summary>
    public const int MaxOutToday = 20;

    /// <summary>Most of the caller's own leave requests shown.</summary>
    public const int MaxRecentLeaves = 5;
}
