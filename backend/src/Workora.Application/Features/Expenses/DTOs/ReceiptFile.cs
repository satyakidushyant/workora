using Workora.Application.Common.Models;

namespace Workora.Application.Features.Expenses.DTOs;

/// <summary>
/// A receipt file read back from storage.
/// </summary>
public sealed record ReceiptFile(Stream Content, string FileName, string ContentType) : IFileContent;
