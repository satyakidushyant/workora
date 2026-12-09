using Microsoft.AspNetCore.Http;

namespace Workora.API.Models;

/// <summary>A check-in or check-out sent as JSON: remarks and, when the company records locations, the browser's location.</summary>
public sealed record PunchRequest(string? Remarks = null, decimal? Latitude = null, decimal? Longitude = null, decimal? Accuracy = null);

/// <summary>A check-in or check-out sent as a form with a selfie.</summary>
public class PunchForm
{
    /// <summary>Remarks, if any.</summary>
    public string? Remarks { get; set; }

    /// <summary>The browser's latitude.</summary>
    public decimal? Latitude { get; set; }

    /// <summary>The browser's longitude.</summary>
    public decimal? Longitude { get; set; }

    /// <summary>The location's accuracy in metres.</summary>
    public decimal? Accuracy { get; set; }

    /// <summary>The selfie: a JPG, PNG or WEBP photo of at most 5 MB.</summary>
    public IFormFile? Selfie { get; set; }
}
