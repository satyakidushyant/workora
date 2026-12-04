using Workora.Application.Common.Models;

namespace Workora.Application.Features.Documents.DTOs;

/// <summary>A document's file, opened for download.</summary>
public sealed record DocumentFile(Stream Content, string FileName, string ContentType) : IFileContent;
