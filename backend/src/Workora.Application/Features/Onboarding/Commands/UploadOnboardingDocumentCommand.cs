using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Hands in (or replaces) the document of an onboarding item.</summary>
public record UploadOnboardingDocumentCommand(Guid ItemId, UploadedFile? File) : IRequest<ApiResponse<OnboardingDetailDto>>;
