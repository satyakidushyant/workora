namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of leave encashment.</summary>
public static class LeaveEncashmentLimits
{
    /// <summary>Longest reason given by the employee.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Longest note from HR.</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Longest stored name of the person who decided.</summary>
    public const int NameMaxLength = 150;

    /// <summary>Most days a leave type may allow to be encashed in a year.</summary>
    public const decimal MaxDaysPerYear = 365m;

    /// <summary>Requests listed at once.</summary>
    public const int MaxListed = 500;
}
