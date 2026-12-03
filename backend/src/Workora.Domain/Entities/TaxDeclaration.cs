using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee's investment declaration for one financial year: the chosen tax regime and the amounts they
/// expect to claim. HR verifies or rejects it. One per employee and financial year.
/// </summary>
public class TaxDeclaration : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company of the employee.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Gets the employee navigation.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Gets the calendar year in which the financial year starts (2026 for April 2026 to March 2027).</summary>
    public int FinancialYearStart { get; private set; }

    /// <summary>Gets the chosen regime.</summary>
    public TaxRegime Regime { get; private set; }

    /// <summary>Gets the section 80C amount (PF, PPF, ELSS, life insurance...).</summary>
    public decimal Section80C { get; private set; }

    /// <summary>Gets the section 80D amount (health insurance).</summary>
    public decimal Section80D { get; private set; }

    /// <summary>Gets the rent paid in the year (for the HRA exemption).</summary>
    public decimal RentPaidAnnual { get; private set; }

    /// <summary>Gets the home-loan interest (section 24b).</summary>
    public decimal HomeLoanInterest { get; private set; }

    /// <summary>Gets any other deductions claimed.</summary>
    public decimal OtherDeductions { get; private set; }

    /// <summary>Gets the review state.</summary>
    public TaxDeclarationStatus Status { get; private set; }

    /// <summary>Gets HR's note on the last review.</summary>
    public string? ReviewerComments { get; private set; }

    /// <summary>Gets when the employee last submitted it.</summary>
    public DateTimeOffset SubmittedAt { get; private set; }

    /// <summary>Gets when HR last reviewed it.</summary>
    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>Gets the user who last reviewed it.</summary>
    public int? ReviewedByUserId { get; private set; }

    private TaxDeclaration() { }

    /// <summary>
    /// Creates a submitted declaration.
    /// </summary>
    public static TaxDeclaration Create(int companyId, int employeeId, int financialYearStart, TaxRegime regime,
        decimal section80C, decimal section80D, decimal rentPaidAnnual, decimal homeLoanInterest, decimal otherDeductions)
    {
        var declaration = new TaxDeclaration
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            FinancialYearStart = financialYearStart,
            IsActive = true
        };
        declaration.Submit(regime, section80C, section80D, rentPaidAnnual, homeLoanInterest, otherDeductions);
        return declaration;
    }

    /// <summary>
    /// Replaces the amounts and sends the declaration to HR again (clears the last review).
    /// </summary>
    public void Submit(TaxRegime regime, decimal section80C, decimal section80D, decimal rentPaidAnnual, decimal homeLoanInterest, decimal otherDeductions)
    {
        Regime = regime;
        Section80C = section80C;
        Section80D = section80D;
        RentPaidAnnual = rentPaidAnnual;
        HomeLoanInterest = homeLoanInterest;
        OtherDeductions = otherDeductions;
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
        ReviewerComments = null;
        ReviewedAt = null;
        ReviewedByUserId = null;
    }

    /// <summary>
    /// Records HR's decision.
    /// </summary>
    public void Review(bool accept, int reviewerUserId, string? comments)
    {
        Status = accept ? TaxDeclarationStatus.Verified : TaxDeclarationStatus.Rejected;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewedByUserId = reviewerUserId;
    }
}
