using Workora.Application.Common.Models;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>A proof's file as a download.</summary>
public sealed record TaxProofFile(Stream Content, string FileName, string ContentType) : IFileContent;
