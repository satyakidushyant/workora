namespace Workora.API.Models;

/// <summary>
/// Multipart form for uploading a company logo.
/// </summary>
public class CompanyLogoForm
{
    /// <summary>The logo (PNG or JPEG, up to 1 MB).</summary>
    public IFormFile? File { get; set; }
}
