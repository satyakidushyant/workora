namespace Workora.API.Models;

/// <summary>
/// Multipart form for handing in an onboarding document.
/// </summary>
public class UploadOnboardingDocumentForm
{
    /// <summary>The document (PDF, JPG, PNG or WEBP).</summary>
    public IFormFile? File { get; set; }
}
