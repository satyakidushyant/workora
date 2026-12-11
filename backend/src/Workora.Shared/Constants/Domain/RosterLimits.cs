namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of rotating shift rosters.
/// </summary>
public static class RosterLimits
{
    /// <summary>Longest roster name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Longest roster description.</summary>
    public const int DescriptionMaxLength = 500;

    /// <summary>Shortest cycle, in days.</summary>
    public const int MinCycleDays = 1;

    /// <summary>Longest cycle, in days (eight weeks).</summary>
    public const int MaxCycleDays = 56;

    /// <summary>How many days after today (India time) a roster's shifts are written out.</summary>
    public const int FillAheadDays = 90;

    /// <summary>Most employees put on a roster at once.</summary>
    public const int MaxEmployeesPerAssign = 500;

    /// <summary>How many days back a roster may start.</summary>
    public const int MaxPastStartDays = 31;

    /// <summary>How many years ahead a roster may start.</summary>
    public const int MaxYearsAhead = 1;

    /// <summary>Earliest year the roster grid shows.</summary>
    public const int MinGridYear = 2000;

    /// <summary>Latest year the roster grid shows.</summary>
    public const int MaxGridYear = 2100;

    /// <summary>Grid cell kind: the employee works a shift that day.</summary>
    public const string CellShift = "shift";

    /// <summary>Grid cell kind: the employee's day off.</summary>
    public const string CellOff = "off";

    /// <summary>Grid cell kind: no shift and not a day off.</summary>
    public const string CellNone = "none";
}
