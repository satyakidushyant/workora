namespace Workora.Shared.Constants.Domain;

/// <summary>Limits and statuses of financial years.</summary>
public static class FinancialYearLimits
{
    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 50;

    /// <summary>Longest year in months (a company's first year may run up to 15 months).</summary>
    public const int MaxMonths = 15;

    /// <summary>Usual length in months, used for the suggested next year.</summary>
    public const int UsualMonths = 12;

    /// <summary>The company's current year.</summary>
    public const string Current = "Current";

    /// <summary>Open and running today, not current.</summary>
    public const string Open = "Open";

    /// <summary>Open and not started yet.</summary>
    public const string Upcoming = "Upcoming";

    /// <summary>Over but not closed.</summary>
    public const string Ended = "Ended";

    /// <summary>Closed.</summary>
    public const string Closed = "Closed";
}
