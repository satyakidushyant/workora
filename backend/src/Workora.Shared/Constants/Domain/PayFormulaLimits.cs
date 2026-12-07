namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of pay formulas.</summary>
public static class PayFormulaLimits
{
    /// <summary>The longest formula.</summary>
    public const int MaxLength = 300;

    /// <summary>The largest monthly basic a structure preview takes.</summary>
    public const decimal MaxPreviewBasic = 100_000_000m;
}
