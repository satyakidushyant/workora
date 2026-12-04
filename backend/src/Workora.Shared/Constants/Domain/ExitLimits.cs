namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of resignations and exits.</summary>
public static class ExitLimits
{
    /// <summary>The longest reason or note.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>The longest clearance step note.</summary>
    public const int ItemNoteMaxLength = 300;

    /// <summary>The longest clearance step title.</summary>
    public const int ItemTitleMaxLength = 150;

    /// <summary>The longest stored person name.</summary>
    public const int NameMaxLength = 150;

    /// <summary>How far ahead a last working day may be.</summary>
    public const int MaxDaysAhead = 180;

    /// <summary>The most exits one list returns.</summary>
    public const int MaxListed = 500;
}
