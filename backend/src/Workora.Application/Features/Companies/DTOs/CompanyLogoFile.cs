using Workora.Application.Common.Models;

namespace Workora.Application.Features.Companies.DTOs;

/// <summary>A company's logo as a download.</summary>
public sealed record CompanyLogoFile(Stream Content, string FileName, string ContentType) : IFileContent;
