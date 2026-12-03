using Microsoft.Extensions.Options;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Infrastructure.Storage;

/// <summary>
/// Implements file storage operations using Cloudinary API for documents, images, and raw media files.
/// </summary>
public class CloudinaryFileStorageService : IFileStorageService
{
    private readonly Cloudinary _cloudinary;
    private readonly CloudinarySettings _settings;
    private readonly ITenantContext _tenantContext;
    private readonly TimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="CloudinaryFileStorageService"/> class.
    /// </summary>
    /// <param name="options">The configured Cloudinary options.</param>
    /// <param name="tenantContext">The tenant context, used to build the tenant folder.</param>
    /// <param name="clock">The clock, used for the year/month folder.</param>
    public CloudinaryFileStorageService(IOptions<CloudinarySettings> options, ITenantContext tenantContext, TimeProvider? clock = null)
    {
        _settings = options.Value;
        _tenantContext = tenantContext;
        _clock = clock ?? TimeProvider.System;
        var account = new Account(
            _settings.CloudName,
            _settings.ApiKey,
            _settings.ApiSecret);

        _cloudinary = new Cloudinary(account);
        _cloudinary.Api.Secure = true;
    }

    /// <summary>
    /// Uploads a file stream asynchronously to Cloudinary and returns the secure URL or public identifier.
    /// </summary>
    /// <param name="fileData">The binary file data stream.</param>
    /// <param name="fileName">The original filename including extension.</param>
    /// <param name="module">The module folder.</param>
    /// <param name="cancellationToken">Cancellation token for async operations.</param>
    /// <returns>The secure HTTPS URL of the uploaded file on Cloudinary.</returns>
    public async Task<string> UploadAsync(Stream fileData, string fileName, string module = "general", CancellationToken cancellationToken = default)
    {
        var folder = StorageFolders.For(_settings.Folder, _tenantContext, module, _clock.GetUtcNow());
        if (fileData == null || fileData.Length == 0)
        {
            throw new ArgumentException(InfrastructureMessages.FileStreamCannotBeNullOr, nameof(fileData));
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var isImage = extension is ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp" or ".svg";

        if (isImage)
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, fileData),
                Folder = folder,
                PublicId = Guid.NewGuid().ToString("N"),
                Overwrite = true
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);
            if (uploadResult.Error != null)
            {
                throw new InvalidOperationException(string.Format(InfrastructureMessages.CloudinaryUploadFailedFormat, uploadResult.Error.Message));
            }

            return uploadResult.SecureUrl?.ToString() ?? uploadResult.Url?.ToString() ?? string.Empty;
        }
        else
        {
            var rawUploadParams = new RawUploadParams
            {
                File = new FileDescription(fileName, fileData),
                Folder = folder,
                PublicId = Guid.NewGuid().ToString("N"),
                Overwrite = true
            };

            var rawUploadResult = await _cloudinary.UploadAsync(rawUploadParams);
            if (rawUploadResult.Error != null)
            {
                throw new InvalidOperationException(string.Format(InfrastructureMessages.CloudinaryRawUploadFailedFormat, rawUploadResult.Error.Message));
            }

            return rawUploadResult.SecureUrl?.ToString() ?? rawUploadResult.Url?.ToString() ?? string.Empty;
        }
    }

    /// <summary>
    /// Deletes a file resource asynchronously from Cloudinary by file URL or public ID.
    /// </summary>
    /// <param name="fileId">The secure URL or Cloudinary public ID of the resource.</param>
    /// <param name="cancellationToken">Cancellation token for async operations.</param>
    public async Task DeleteAsync(string fileId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return;
        }

        var publicId = ExtractPublicIdFromUrl(fileId);
        var deleteParams = new DeletionParams(publicId);
        await _cloudinary.DestroyAsync(deleteParams);
    }

    /// <inheritdoc />
    public async Task<Stream?> OpenReadAsync(string fileId, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(fileId, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || !uri.Host.EndsWith("cloudinary.com", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        using var response = await Http.GetAsync(uri, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var buffer = new MemoryStream();
        await response.Content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        return buffer;
    }

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    /// <summary>
    /// Extracts the Cloudinary public identifier from a full secure Cloudinary resource URL.
    /// </summary>
    /// <param name="urlOrPublicId">The resource URL or public ID.</param>
    /// <returns>Clean public ID usable for deletion and management operations.</returns>
    private static string ExtractPublicIdFromUrl(string urlOrPublicId)
    {
        if (!urlOrPublicId.Contains("cloudinary.com"))
        {
            return urlOrPublicId;
        }

        try
        {
            var uri = new Uri(urlOrPublicId);
            var segments = uri.AbsolutePath.Split('/');
            var uploadIndex = Array.IndexOf(segments, "upload");
            if (uploadIndex >= 0 && uploadIndex + 2 < segments.Length)
            {
                var relativePath = string.Join("/", segments[(uploadIndex + 2)..]);
                var dotIndex = relativePath.LastIndexOf('.');
                return dotIndex > 0 ? relativePath[..dotIndex] : relativePath;
            }

            return Path.GetFileNameWithoutExtension(urlOrPublicId);
        }
        catch
        {
            return urlOrPublicId;
        }
    }
}
