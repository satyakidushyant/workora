using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A proof (receipt, certificate, statement) an employee uploads for one section of their tax declaration, and Finance's check of it
/// (FR-29.5). The file itself is in storage under <see cref="FileKey"/>.
/// </summary>
public class TaxDeclarationProof : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company of the declaration.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the declaration.</summary>
    public int TaxDeclarationId { get; private set; }

    /// <summary>Gets the declaration.</summary>
    public TaxDeclaration TaxDeclaration { get; private set; } = null!;

    /// <summary>Gets the section it backs.</summary>
    public TaxProofSection Section { get; private set; }

    /// <summary>Gets the amount it proves.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Gets what it is, in the employee's words ("LIC premium", "Rent, April to June").</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the storage key of the file.</summary>
    public string FileKey { get; private set; } = null!;

    /// <summary>Gets the name of the uploaded file.</summary>
    public string FileName { get; private set; } = null!;

    /// <summary>Gets the MIME type, worked out from the file's bytes.</summary>
    public string ContentType { get; private set; } = null!;

    /// <summary>Gets the size in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Gets when it was uploaded.</summary>
    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>Gets Finance's decision.</summary>
    public TaxProofStatus Status { get; private set; }

    /// <summary>Gets Finance's note, required when it is rejected.</summary>
    public string? ReviewerComments { get; private set; }

    /// <summary>Gets when Finance last decided.</summary>
    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>Gets the user who last decided.</summary>
    public int? ReviewedByUserId { get; private set; }

    private TaxDeclarationProof() { }

    /// <summary>A new proof waiting for Finance.</summary>
    internal static TaxDeclarationProof Create(TaxDeclaration declaration, TaxProofSection section, decimal amount, string? description,
        string fileKey, string fileName, string contentType, long sizeBytes, DateTimeOffset at) => new()
    {
        CompanyId = declaration.CompanyId,
        TaxDeclarationId = declaration.Id,
        TaxDeclaration = declaration,
        Section = section,
        Amount = amount,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        FileKey = fileKey,
        FileName = fileName,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        UploadedAt = at,
        Status = TaxProofStatus.Pending,
        IsActive = true
    };

    /// <summary>Records Finance's decision; it may be changed until proof checking is closed.</summary>
    internal void Review(bool accept, int reviewerUserId, string? comments, DateTimeOffset at)
    {
        Status = accept ? TaxProofStatus.Verified : TaxProofStatus.Rejected;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
        ReviewedAt = at;
        ReviewedByUserId = reviewerUserId;
    }
}
