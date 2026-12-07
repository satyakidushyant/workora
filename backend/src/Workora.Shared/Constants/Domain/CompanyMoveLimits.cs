namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of moving an employee to another company.</summary>
public static class CompanyMoveLimits
{
    /// <summary>How far back a move date may be.</summary>
    public const int MaxDaysBack = 60;

    /// <summary>How far ahead a move date may be.</summary>
    public const int MaxDaysAhead = 30;

    /// <summary>The longest reason.</summary>
    public const int ReasonMaxLength = 300;

    /// <summary>The history entry on the record left behind.</summary>
    public const string MovedOutEvent = "Moved to another company";

    /// <summary>The history entry on the new record.</summary>
    public const string MovedInEvent = "Joined from another company";

    /// <summary>How many linked records are followed at most.</summary>
    public const int MaxRecords = 20;
}
