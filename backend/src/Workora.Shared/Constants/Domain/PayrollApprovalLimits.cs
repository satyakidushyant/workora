namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of the payroll approval chain (FR-28.3).</summary>
public static class PayrollApprovalLimits
{
    /// <summary>The most levels a company's chain has.</summary>
    public const int MaxLevels = 5;

    /// <summary>The longest level name.</summary>
    public const int NameMaxLength = 50;

    /// <summary>The longest reason for sending a run back.</summary>
    public const int ReasonMaxLength = 500;
}
