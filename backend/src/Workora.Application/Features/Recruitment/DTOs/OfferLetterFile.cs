using Workora.Application.Common.Models;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>An offer letter PDF as a download.</summary>
public sealed record OfferLetterFile(Stream Content, string FileName, string ContentType) : IFileContent;
