using Workora.Domain.Enums;

namespace Workora.API.Models;

/// <summary>
/// Multipart form carrying a tax-declaration proof.
/// </summary>
public class TaxProofForm
{
    /// <summary>The proof: a PDF, JPG or PNG of at most 5 MB.</summary>
    public IFormFile? File { get; set; }

    /// <summary>The financial year of the declaration (2026 for April 2026 to March 2027).</summary>
    public int FinancialYearStart { get; set; }

    /// <summary>The section it backs: 1 80C, 2 80D, 3 rent, 4 home-loan interest, 5 other.</summary>
    public TaxProofSection Section { get; set; }

    /// <summary>The amount it shows.</summary>
    public decimal Amount { get; set; }

    /// <summary>What it is ("LIC premium").</summary>
    public string? Description { get; set; }
}
