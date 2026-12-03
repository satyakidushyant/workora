using Microsoft.Extensions.Configuration;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Infrastructure.Storage;

/// <summary>
/// Stores files on the local disk. For development and automated tests (<c>Storage:Provider = Local</c>);
/// production uses Cloudinary. Ids look like <c>local/tenants/.../file.pdf</c>.
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    private const string Prefix = "local/";
    private readonly string _root;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalFileStorageService"/> class.
    /// </summary>
    public LocalFileStorageService(IConfiguration configuration, ITenantContext tenantContext)
    {
        _root = Path.GetFullPath(configuration["Storage:LocalRoot"] is { Length: > 0 } root
            ? root
            : Path.Combine(AppContext.BaseDirectory, "uploads"));
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<string> UploadAsync(Stream fileData, string fileName, string module = "general", CancellationToken cancellationToken = default)
    {
        if (fileData == null || fileData.Length == 0)
        {
            throw new ArgumentException(InfrastructureMessages.FileStreamCannotBeNullOr, nameof(fileData));
        }

        var folder = StorageFolders.For(null, _tenantContext, module, DateTimeOffset.UtcNow);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var relative = $"{folder}/{Guid.NewGuid():N}{extension}";
        var full = Resolve(relative)!;
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using (var target = File.Create(full))
        {
            await fileData.CopyToAsync(target, cancellationToken);
        }

        return Prefix + relative;
    }

    /// <inheritdoc />
    public Task DeleteAsync(string fileId, CancellationToken cancellationToken = default)
    {
        var full = FromId(fileId);
        if (full != null && File.Exists(full))
        {
            File.Delete(full);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<Stream?> OpenReadAsync(string fileId, CancellationToken cancellationToken = default)
    {
        var full = FromId(fileId);
        Stream? stream = full != null && File.Exists(full) ? File.OpenRead(full) : null;
        return Task.FromResult(stream);
    }

    private string? FromId(string fileId) =>
        fileId.StartsWith(Prefix, StringComparison.Ordinal) ? Resolve(fileId[Prefix.Length..]) : null;

    /// <summary>Maps a relative path under the root; null if it would escape the root.</summary>
    private string? Resolve(string relative)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar)));
        return full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }
}
