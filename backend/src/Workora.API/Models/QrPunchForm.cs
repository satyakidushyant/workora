using Microsoft.AspNetCore.Http;

namespace Workora.API.Models;

/// <summary>A QR scan sent as a form: the code, and the location and selfie as for a web check-in.</summary>
public class QrPunchForm
{
    /// <summary>The code scanned from the gate screen.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>The browser's latitude.</summary>
    public decimal? Latitude { get; set; }

    /// <summary>The browser's longitude.</summary>
    public decimal? Longitude { get; set; }

    /// <summary>The location's accuracy in metres.</summary>
    public decimal? Accuracy { get; set; }

    /// <summary>The selfie: a JPG, PNG or WEBP photo of at most 5 MB.</summary>
    public IFormFile? Selfie { get; set; }
}
