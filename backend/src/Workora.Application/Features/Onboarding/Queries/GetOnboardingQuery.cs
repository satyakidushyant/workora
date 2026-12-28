using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>An onboarding with its items.</summary>
public record GetOnboardingQuery(Guid Id) : IRequest<ApiResponse<OnboardingDetailDto>>;
