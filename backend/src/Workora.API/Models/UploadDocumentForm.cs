using Workora.Domain.Enums;

namespace Workora.API.Models;

/// <summary>
/// Multipart form for uploading a document.
/// </summary>
public class UploadDocumentForm
{
    /// <summary>The employee it is about; empty for a company document.</summary>
    public Guid? EmployeeId { get; set; }

    /// <summary>Title, e.g. "PAN card".</summary>
    public string? Title { get; set; }

    /// <summary>What it is.</summary>
    public DocumentCategory Category { get; set; }

    /// <summary>When it was issued, if known.</summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>When it expires, if it does.</summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>A company document every employee may see.</summary>
    public bool IsShared { get; set; }

    /// <summary>The file (PDF, JPG, PNG, WEBP, DOC or DOCX).</summary>
    public IFormFile? File { get; set; }
}
