namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of payheads.</summary>
public static class PayheadLimits
{
    /// <summary>Longest code.</summary>
    public const int MaxCodeLength = 20;

    /// <summary>Longest name.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Largest fixed monthly amount.</summary>
    public const decimal MaxAmount = 10_000_000m;

    /// <summary>Largest percentage.</summary>
    public const decimal MaxPercent = 100m;

    /// <summary>Letters, digits and underscores only (stored in capitals).</summary>
    public const string CodePattern = "^[A-Za-z0-9_]+$";
}
