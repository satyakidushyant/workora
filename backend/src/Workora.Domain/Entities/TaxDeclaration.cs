using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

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

    /// <summary>Gets the city the employee rents in, for the HRA exemption; null for anywhere else.</summary>
    public RentCity? RentCity { get; private set; }

    /// <summary>Gets the taxable salary from an earlier employer in the year, before the standard deduction.</summary>
    public decimal PreviousEmployerIncome { get; private set; }

    /// <summary>Gets the tax that employer deducted.</summary>
    public decimal PreviousEmployerTax { get; private set; }

    private readonly List<TaxDeclarationProof> _proofs = new();

    /// <summary>Gets the proofs uploaded for it (FR-29.5).</summary>
    public IReadOnlyCollection<TaxDeclarationProof> Proofs => _proofs.AsReadOnly();

    /// <summary>Gets when Finance closed proof checking; from then on tax is worked out from the verified proofs.</summary>
    public DateTimeOffset? ProofsClosedAt { get; private set; }

    /// <summary>Gets the user who closed proof checking.</summary>
    public int? ProofsClosedByUserId { get; private set; }

    private TaxDeclaration() { }

    /// <summary>
    /// Creates a submitted declaration.
    /// </summary>
    public static TaxDeclaration Create(int companyId, int employeeId, int financialYearStart, TaxRegime regime,
        decimal section80C, decimal section80D, decimal rentPaidAnnual, decimal homeLoanInterest, decimal otherDeductions,
        RentCity? rentCity = null, decimal previousEmployerIncome = 0m, decimal previousEmployerTax = 0m)
    {
        var declaration = new TaxDeclaration
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            FinancialYearStart = financialYearStart,
            IsActive = true
        };
        declaration.Submit(regime, section80C, section80D, rentPaidAnnual, homeLoanInterest, otherDeductions, rentCity, previousEmployerIncome, previousEmployerTax);
        return declaration;
    }

    /// <summary>
    /// Replaces the amounts and sends the declaration to HR again (clears the last review).
    /// </summary>
    public void Submit(TaxRegime regime, decimal section80C, decimal section80D, decimal rentPaidAnnual, decimal homeLoanInterest, decimal otherDeductions,
        RentCity? rentCity = null, decimal previousEmployerIncome = 0m, decimal previousEmployerTax = 0m)
    {
        Regime = regime;
        Section80C = section80C;
        Section80D = section80D;
        RentPaidAnnual = rentPaidAnnual;
        HomeLoanInterest = homeLoanInterest;
        OtherDeductions = otherDeductions;
        RentCity = rentCity;
        PreviousEmployerIncome = previousEmployerIncome;
        PreviousEmployerTax = previousEmployerTax;
        Status = TaxDeclarationStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
        ReviewerComments = null;
        ReviewedAt = null;
        ReviewedByUserId = null;
    }

    /// <summary>The amount declared for a section.</summary>
    public decimal DeclaredFor(TaxProofSection section) => section switch
    {
        TaxProofSection.Section80C => Section80C,
        TaxProofSection.Section80D => Section80D,
        TaxProofSection.Rent => RentPaidAnnual,
        TaxProofSection.HomeLoanInterest => HomeLoanInterest,
        _ => OtherDeductions
    };

    /// <summary>The total of a section's verified proofs.</summary>
    public decimal ProvenFor(TaxProofSection section) =>
        _proofs.Where(p => p.Section == section && p.Status == TaxProofStatus.Verified).Sum(p => p.Amount);

    /// <summary>What tax is worked out with for a section: the declared amount, or once proof checking is closed, no more than the
    /// verified proofs show.</summary>
    public decimal AllowedFor(TaxProofSection section) =>
        ProofsClosedAt == null ? DeclaredFor(section) : Math.Min(DeclaredFor(section), ProvenFor(section));

    /// <summary>Adds a proof for a declared section of an old-regime declaration, while proof checking is open.</summary>
    public TaxDeclarationProof AddProof(TaxProofSection section, decimal amount, string? description, string fileKey, string fileName,
        string contentType, long sizeBytes, DateTimeOffset at)
    {
        if (ProofsClosedAt != null) throw new DomainException(ComplianceMessages.TaxProofsClosed);
        if (Regime != TaxRegime.Old) throw new DomainException(ComplianceMessages.TaxProofsOldRegimeOnly);
        if (DeclaredFor(section) <= 0) throw new DomainException(ComplianceMessages.TaxProofSectionNotDeclared);
        if (_proofs.Count >= TaxDeclarationLimits.MaxProofs) throw new DomainException(ComplianceMessages.TaxProofsFull);
        var proof = TaxDeclarationProof.Create(this, section, amount, description, fileKey, fileName, contentType, sizeBytes, at);
        _proofs.Add(proof);
        return proof;
    }

    /// <summary>Takes back a proof Finance has not checked yet.</summary>
    public void RemoveProof(TaxDeclarationProof proof)
    {
        if (ProofsClosedAt != null) throw new DomainException(ComplianceMessages.TaxProofsClosed);
        if (proof.Status != TaxProofStatus.Pending) throw new DomainException(ComplianceMessages.TaxProofAlreadyChecked);
        _proofs.Remove(proof);
    }

    /// <summary>Records Finance's decision on a proof while proof checking is open.</summary>
    public void ReviewProof(TaxDeclarationProof proof, bool accept, int reviewerUserId, string? comments, DateTimeOffset at)
    {
        if (ProofsClosedAt != null) throw new DomainException(ComplianceMessages.TaxProofsClosed);
        proof.Review(accept, reviewerUserId, comments, at);
    }

    /// <summary>Closes proof checking of a verified declaration once no proof waits; tax then follows the verified proofs.</summary>
    public void CloseProofs(int userId, DateTimeOffset at)
    {
        if (ProofsClosedAt != null) throw new DomainException(ComplianceMessages.TaxProofsAlreadyClosed);
        if (Status != TaxDeclarationStatus.Verified) throw new DomainException(ComplianceMessages.TaxProofsCloseNeedsVerified);
        if (_proofs.Any(p => p.Status == TaxProofStatus.Pending)) throw new DomainException(ComplianceMessages.TaxProofsStillPending);
        ProofsClosedAt = at;
        ProofsClosedByUserId = userId;
    }

    /// <summary>Opens proof checking again; tax goes back to the declared amounts.</summary>
    public void ReopenProofs()
    {
        if (ProofsClosedAt == null) throw new DomainException(ComplianceMessages.TaxProofsNotClosed);
        ProofsClosedAt = null;
        ProofsClosedByUserId = null;
    }

    /// <summary>Opens a verified declaration so the employee can change it; what it says keeps counting until they do.</summary>
    public void Reopen()
    {
        if (Status != TaxDeclarationStatus.Verified) throw new DomainException(ComplianceMessages.TaxDeclarationNotVerified);
        if (ProofsClosedAt != null) throw new DomainException(ComplianceMessages.TaxDeclarationReopenProofsFirst);
        Status = TaxDeclarationStatus.Submitted;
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
