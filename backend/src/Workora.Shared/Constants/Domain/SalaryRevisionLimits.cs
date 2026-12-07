namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of salary revisions.</summary>
public static class SalaryRevisionLimits
{
    /// <summary>The longest reason.</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>The longest review note or rejection reason.</summary>
    public const int NoteMaxLength = 500;

    /// <summary>The longest stored person name.</summary>
    public const int NameMaxLength = 150;

    /// <summary>The largest cut, in percent.</summary>
    public const decimal MinPercent = -50m;

    /// <summary>The largest raise, in percent.</summary>
    public const decimal MaxPercent = 100m;

    /// <summary>A monthly basic salary must stay below this, as when a salary is assigned.</summary>
    public const decimal MaxSalary = 100_000_000m;

    /// <summary>How far ahead a revision may take effect.</summary>
    public const int MaxDaysAhead = 365;

    /// <summary>The most revisions one list returns.</summary>
    public const int MaxListed = 500;

    /// <summary>How many months back a raise may start, its arrears paid for months already paid at the old salary.</summary>
    public const int MaxArrearMonths = 12;
}
