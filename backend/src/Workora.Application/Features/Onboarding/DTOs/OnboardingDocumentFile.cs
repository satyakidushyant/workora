using Workora.Application.Common.Models;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>A handed-in document, opened for download.</summary>
public sealed record OnboardingDocumentFile(Stream Content, string FileName, string ContentType) : IFileContent;
