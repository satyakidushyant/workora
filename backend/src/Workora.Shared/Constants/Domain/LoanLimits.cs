namespace Workora.Shared.Constants.Domain;

/// <summary>Limits on loan requests.</summary>
public static class LoanLimits
{
    /// <summary>Largest amount that can be requested.</summary>
    public const decimal MaxPrincipal = 1000000m;

    /// <summary>Longest repayment period in months.</summary>
    public const int MaxTenureMonths = 60;

    /// <summary>Longest note on closing a loan early.</summary>
    public const int ClosureNoteMaxLength = 500;
}
