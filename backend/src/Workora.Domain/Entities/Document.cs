using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A stored document of a company: an employee's document (Aadhaar, PAN, certificates, contracts…) or a company document.
/// Files are stored privately and served only through the API (FR-34.4).
/// An employee's own upload waits for HR (Submitted → Verified, or Rejected with a reason); HR's uploads are verified.
/// </summary>
public class Document : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The company it belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The employee it is about, or null for a company document.</summary>
    public int? EmployeeId { get; private set; }

    /// <summary>The employee it is about.</summary>
    public Employee? Employee { get; private set; }

    /// <summary>Title, e.g. "PAN card" or "GST registration".</summary>
    public string Title { get; private set; } = null!;

    /// <summary>What it is.</summary>
    public DocumentCategory Category { get; private set; } = DocumentCategory.Other;

    /// <summary>When it was issued, if known.</summary>
    public DateOnly? IssueDate { get; private set; }

    /// <summary>When it expires, if it does (FR-34.2).</summary>
    public DateOnly? ExpiryDate { get; private set; }

    /// <summary>A company document every employee may see.</summary>
    public bool IsShared { get; private set; }

    /// <summary>Storage key of the file.</summary>
    public string FileKey { get; private set; } = null!;

    /// <summary>Original file name.</summary>
    public string FileName { get; private set; } = null!;

    /// <summary>Content type the file is served with.</summary>
    public string ContentType { get; private set; } = null!;

    /// <summary>Size of the file.</summary>
    public long FileSizeBytes { get; private set; }

    /// <summary>Whether HR has checked it.</summary>
    public DocumentStatus Status { get; private set; } = DocumentStatus.Verified;

    /// <summary>Who uploaded the current file.</summary>
    public string? UploadedByName { get; private set; }

    /// <summary>When the current file was uploaded.</summary>
    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>Who verified or sent it back.</summary>
    public string? ReviewedByName { get; private set; }

    /// <summary>When it was verified or sent back.</summary>
    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>Why it was sent back.</summary>
    public string? RejectReason { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private Document() { }

    /// <summary>Uploads a document; <paramref name="verified"/> when HR uploads it, otherwise it waits for HR.</summary>
    public static Document Create(int companyId, int? employeeId, string title, DocumentCategory category, DateOnly? issueDate, DateOnly? expiryDate,
        bool isShared, string fileKey, string fileName, string contentType, long fileSizeBytes, string uploadedByName, bool verified, DateTimeOffset at)
    {
        var document = new Document { CompanyId = companyId, EmployeeId = employeeId, IsActive = true };
        document.SetDetails(title, category, issueDate, expiryDate, isShared);
        document.SetFile(fileKey, fileName, contentType, fileSizeBytes, uploadedByName, verified, at);
        return document;
    }

    /// <summary>Changes the details. An employee's change goes back to HR for a check.</summary>
    public void Update(string title, DocumentCategory category, DateOnly? issueDate, DateOnly? expiryDate, bool isShared, bool byEmployee)
    {
        SetDetails(title, category, issueDate, expiryDate, isShared);
        if (byEmployee) Resubmit();
    }

    /// <summary>Puts a new file in place of the old one; <paramref name="verified"/> when HR does it.</summary>
    public void ReplaceFile(string fileKey, string fileName, string contentType, long fileSizeBytes, string uploadedByName, bool verified, DateTimeOffset at) =>
        SetFile(fileKey, fileName, contentType, fileSizeBytes, uploadedByName, verified, at);

    /// <summary>HR confirms the document is right.</summary>
    public void Verify(string reviewerName, DateTimeOffset at)
    {
        if (Status == DocumentStatus.Verified) throw new DomainException(DocumentMessages.AlreadyVerified);
        Status = DocumentStatus.Verified;
        ReviewedByName = reviewerName;
        ReviewedAt = at;
        RejectReason = null;
    }

    /// <summary>HR sends a handed-in document back.</summary>
    public void Reject(string reason, string reviewerName, DateTimeOffset at)
    {
        if (Status != DocumentStatus.Submitted) throw new DomainException(DocumentMessages.NotWaitingForCheck);
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(DocumentMessages.ReasonIsRequired);
        if (reason.Trim().Length > DocumentLimits.ReasonMax) throw new DomainException(DocumentMessages.TextTooLong);
        Status = DocumentStatus.Rejected;
        ReviewedByName = reviewerName;
        ReviewedAt = at;
        RejectReason = reason.Trim();
    }

    /// <summary>Removes it from every list; the file is kept.</summary>
    public void Delete(DateTimeOffset at)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAt = at;
    }

    /// <summary>Days until it expires (negative when expired), or null when it does not expire.</summary>
    public int? DaysToExpiry(DateOnly today) => ExpiryDate.HasValue ? ExpiryDate.Value.DayNumber - today.DayNumber : null;

    private void SetDetails(string title, DocumentCategory category, DateOnly? issueDate, DateOnly? expiryDate, bool isShared)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(DocumentMessages.TitleIsRequired);
        if (title.Trim().Length > DocumentLimits.TitleMax) throw new DomainException(DocumentMessages.TextTooLong);
        if (!Enum.IsDefined(category)) throw new DomainException(DocumentMessages.ChooseCategory);
        if (issueDate.HasValue && expiryDate.HasValue && expiryDate.Value < issueDate.Value) throw new DomainException(DocumentMessages.ExpiryBeforeIssue);
        if (isShared && EmployeeId.HasValue) throw new DomainException(DocumentMessages.OnlyCompanyDocumentsShared);
        Title = title.Trim();
        Category = category;
        IssueDate = issueDate;
        ExpiryDate = expiryDate;
        IsShared = isShared;
    }

    private void SetFile(string fileKey, string fileName, string contentType, long fileSizeBytes, string uploadedByName, bool verified, DateTimeOffset at)
    {
        FileKey = fileKey;
        FileName = fileName;
        ContentType = contentType;
        FileSizeBytes = fileSizeBytes;
        UploadedByName = uploadedByName;
        UploadedAt = at;
        if (verified)
        {
            Status = DocumentStatus.Verified;
            ReviewedByName = uploadedByName;
            ReviewedAt = at;
            RejectReason = null;
        }
        else
        {
            Resubmit();
        }
    }

    private void Resubmit()
    {
        Status = DocumentStatus.Submitted;
        ReviewedByName = null;
        ReviewedAt = null;
        RejectReason = null;
    }
}
