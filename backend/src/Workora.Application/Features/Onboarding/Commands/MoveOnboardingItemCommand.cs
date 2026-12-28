using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Completes, sends back (with a reason), waives (with a reason) or reopens an onboarding item.</summary>
public record MoveOnboardingItemCommand(Guid ItemId, OnboardingItemMove Move, string? Note) : IRequest<ApiResponse<OnboardingDetailDto>>;
