namespace Workora.Shared.Constants.Domain;

/// <summary>Values of payroll runs per company or per branch (FR-28.1).</summary>
public static class PayrollRunLimits
{
    /// <summary>Coverage mode: the month has no regular run yet.</summary>
    public const string ModeNone = "none";

    /// <summary>Coverage mode: the month is run for the whole company.</summary>
    public const string ModeCompany = "company";

    /// <summary>Coverage mode: the month is run branch by branch.</summary>
    public const string ModeBranches = "branches";

    /// <summary>How a month is named in messages, for example "December 2026".</summary>
    public const string MonthNameFormat = "MMMM yyyy";

    /// <summary>What joins branch names in a message.</summary>
    public const string NameSeparator = ", ";

    /// <summary>The earliest year a run may be made for.</summary>
    public const int MinYear = 2000;

    /// <summary>The latest year a run may be made for.</summary>
    public const int MaxYear = 2100;
}
