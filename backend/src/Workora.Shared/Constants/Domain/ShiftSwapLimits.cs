namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of shift swap requests.</summary>
public static class ShiftSwapLimits
{
    /// <summary>Longest reason.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Longest note from the colleague or HR.</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Longest stored name of the person who decided.</summary>
    public const int NameMaxLength = 150;

    /// <summary>How many days ahead a swap may be asked for.</summary>
    public const int MaxDaysAhead = 60;

    /// <summary>Most requests listed at once.</summary>
    public const int MaxListed = 500;
}
