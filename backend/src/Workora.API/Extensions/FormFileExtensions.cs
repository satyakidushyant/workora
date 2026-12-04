using Workora.Application.Common.Models;

namespace Workora.API.Extensions;

/// <summary>
/// Turns uploaded form files into the <see cref="UploadedFile"/> the application layer reads.
/// </summary>
public static class FormFileExtensions
{
    /// <summary>The file, or null when none was sent. An empty file is passed on so the validator can say so.</summary>
    /// <param name="file">The form file.</param>
    public static UploadedFile? ToUploadedFile(this IFormFile? file) =>
        file == null ? null : new UploadedFile(file.OpenReadStream(), file.FileName, file.ContentType ?? string.Empty, file.Length);

    /// <summary>The file, or null when none or an empty one was sent (for optional attachments).</summary>
    /// <param name="file">The form file.</param>
    public static UploadedFile? ToOptionalUploadedFile(this IFormFile? file) =>
        file is { Length: > 0 } ? file.ToUploadedFile() : null;
}
