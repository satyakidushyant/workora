using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>A page of the active company's onboardings and the headline numbers.</summary>
public record GetOnboardingsQuery : PagedQueryBase, IRequest<ApiResponse<OnboardingPageDto>>
{
    /// <summary>One status.</summary>
    public OnboardingStatus? Status { get; init; }

    /// <summary>Only onboardings in progress with an item past its due date.</summary>
    public bool OverdueOnly { get; init; }
}
