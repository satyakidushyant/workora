using Workora.Application.Common.Models;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>A Form 16 PDF as a download.</summary>
public sealed record Form16File(Stream Content, string FileName, string ContentType) : IFileContent;
