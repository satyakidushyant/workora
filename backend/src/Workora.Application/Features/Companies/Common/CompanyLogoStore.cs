using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Pdf;

namespace Workora.Application.Features.Companies.Common;

/// <summary>A company's logo file.</summary>
/// <param name="Bytes">The PNG or JPEG file.</param>
/// <param name="ContentType">image/png or image/jpeg.</param>
public sealed record CompanyLogo(byte[] Bytes, string ContentType)
{
    private PdfImage? _image;
    private bool _loaded;

    /// <summary>The picture for a PDF, or null when it cannot be placed.</summary>
    public PdfImage? Image
    {
        get
        {
            if (!_loaded) { _image = PdfImage.Load(Bytes); _loaded = true; }
            return _image;
        }
    }

    /// <summary>The logo inline, for an HTML page.</summary>
    public string DataUri => $"data:{ContentType};base64,{Convert.ToBase64String(Bytes)}";

    /// <summary>The logo when <paramref name="bytes"/> is a PNG or JPEG, else null.</summary>
    public static CompanyLogo? From(byte[] bytes) => PdfImage.ContentType(bytes) is { } type ? new CompanyLogo(bytes, type) : null;
}

/// <summary>Reads a company's logo from file storage.</summary>
public interface ICompanyLogoStore
{
    /// <summary>The logo stored under <paramref name="fileKey"/>, or null when there is none or it is gone.</summary>
    Task<CompanyLogo?> LoadAsync(string? fileKey, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class CompanyLogoStore : ICompanyLogoStore
{
    private readonly IFileStorageService _storage;

    /// <summary>Initializes a new instance.</summary>
    public CompanyLogoStore(IFileStorageService storage) => _storage = storage;

    /// <inheritdoc />
    public async Task<CompanyLogo?> LoadAsync(string? fileKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileKey)) return null;
        await using var stream = await _storage.OpenReadAsync(fileKey, cancellationToken);
        if (stream == null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return CompanyLogo.From(buffer.ToArray());
    }
}
