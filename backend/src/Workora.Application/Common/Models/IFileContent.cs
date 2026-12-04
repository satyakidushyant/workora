namespace Workora.Application.Common.Models;

/// <summary>
/// A stored file opened for download; the API turns it into a file response.
/// </summary>
public interface IFileContent
{
    /// <summary>The file's bytes.</summary>
    Stream Content { get; }

    /// <summary>The name the browser saves it under.</summary>
    string FileName { get; }

    /// <summary>The MIME type.</summary>
    string ContentType { get; }
}
