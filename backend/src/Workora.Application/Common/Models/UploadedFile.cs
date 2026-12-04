namespace Workora.Application.Common.Models;

/// <summary>
/// A file uploaded with a request. The stream belongs to the request: ASP.NET Core disposes it when the request ends.
/// </summary>
public sealed record UploadedFile(Stream Content, string FileName, string ContentType, long Length);
