using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>The document handed in for an onboarding item.</summary>
public record GetOnboardingDocumentQuery(int ItemId) : IRequest<ApiResponse<OnboardingDocumentFile>>;
