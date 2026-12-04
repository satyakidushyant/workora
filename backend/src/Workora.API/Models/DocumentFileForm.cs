namespace Workora.API.Models;

/// <summary>
/// Multipart form carrying a new file for a document.
/// </summary>
public class DocumentFileForm
{
    /// <summary>The file (PDF, JPG, PNG, WEBP, DOC or DOCX).</summary>
    public IFormFile? File { get; set; }
}
