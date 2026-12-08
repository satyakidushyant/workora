namespace Workora.Domain.Enums;

/// <summary>The part of a tax declaration a proof backs.</summary>
public enum TaxProofSection
{
    /// <summary>Section 80C investments (PF, PPF, ELSS, life insurance...).</summary>
    Section80C = 1,

    /// <summary>Section 80D health insurance.</summary>
    Section80D = 2,

    /// <summary>Rent paid (rent receipts, rental agreement).</summary>
    Rent = 3,

    /// <summary>Home-loan interest, section 24(b).</summary>
    HomeLoanInterest = 4,

    /// <summary>Other deductions.</summary>
    Other = 5
}
