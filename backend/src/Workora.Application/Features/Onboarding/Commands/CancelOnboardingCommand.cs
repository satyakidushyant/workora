using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Cancels an onboarding in progress.</summary>
public record CancelOnboardingCommand(Guid Id, string Reason) : IRequest<ApiResponse<OnboardingDetailDto>>;
