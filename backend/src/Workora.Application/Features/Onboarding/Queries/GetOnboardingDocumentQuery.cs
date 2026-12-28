using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>The document handed in for an onboarding item.</summary>
public record GetOnboardingDocumentQuery(Guid ItemId) : IRequest<ApiResponse<OnboardingDocumentFile>>;
