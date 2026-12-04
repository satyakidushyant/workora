namespace Workora.API.Models;

/// <summary>
/// Multipart form for attaching a file to a policy's draft version.
/// </summary>
public class PolicyFileForm
{
    /// <summary>The file (PDF, DOC or DOCX).</summary>
    public IFormFile? File { get; set; }
}
