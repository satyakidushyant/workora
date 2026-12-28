namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits on declared amounts.
/// </summary>
public static class TaxDeclarationLimits
{
    /// <summary>Section 80C cap per year.</summary>
    public const decimal Section80C = 150000m;

    /// <summary>Section 80D cap per year (self, family and senior-citizen parents).</summary>
    public const decimal Section80D = 100000m;

    /// <summary>Interest on a self-occupied home loan, section 24(b).</summary>
    public const decimal HomeLoanInterest = 200000m;

    /// <summary>Upper bound for rent and other amounts, to catch typing mistakes.</summary>
    public const decimal Other = 10000000m;

    /// <summary>Upper bound for pay from an earlier employer, to catch typing mistakes.</summary>
    public const decimal PreviousEmployer = 1000000000m;

    /// <summary>Proofs one declaration may have (FR-29.5).</summary>
    public const int MaxProofs = 20;

    /// <summary>Largest proof file: 5 MB.</summary>
    public const long ProofMaxBytes = 5 * 1024 * 1024;

    /// <summary>File types a proof may be.</summary>
    public static readonly IReadOnlySet<string> ProofExtensions = new HashSet<string> { ".pdf", ".jpg", ".jpeg", ".png" };

    /// <summary>Storage folder of proof files.</summary>
    public const string ProofStorageModule = "tax-proofs";

    /// <summary>Length of a proof's description.</summary>
    public const int ProofDescriptionMaxLength = 200;

    /// <summary>Length of Finance's comment on a proof.</summary>
    public const int ProofCommentsMaxLength = 500;

    /// <summary>Length of a proof's storage key.</summary>
    public const int ProofFileKeyMaxLength = 500;

    /// <summary>Length of a proof's file name.</summary>
    public const int ProofFileNameMaxLength = 255;

    /// <summary>Length of a proof's MIME type.</summary>
    public const int ProofContentTypeMaxLength = 100;
}
