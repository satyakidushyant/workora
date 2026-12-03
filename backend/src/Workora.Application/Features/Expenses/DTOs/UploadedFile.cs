namespace Workora.Application.Features.Expenses.DTOs;

/// <summary>
/// A file uploaded with a request.
/// </summary>
public sealed record UploadedFile(Stream Content, string FileName, string ContentType, long Length);
