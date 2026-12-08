using Workora.Domain.Enums;

namespace Workora.API.Models;

/// <summary>
/// Multipart form carrying a visit's client signature or a photo.
/// </summary>
public class FieldVisitFileForm
{
    /// <summary>The file: a PNG signature (at most 512 KB) or a JPG, PNG or WEBP photo (at most 5 MB).</summary>
    public IFormFile? File { get; set; }

    /// <summary>1 for the signature, 2 for a photo.</summary>
    public FieldVisitFileKind Kind { get; set; }

    /// <summary>The name of the person who signed; required for a signature.</summary>
    public string? SignedBy { get; set; }

    /// <summary>Where it was taken, when the phone gave a location.</summary>
    public decimal? Latitude { get; set; }

    /// <summary>Where it was taken, when the phone gave a location.</summary>
    public decimal? Longitude { get; set; }
}
