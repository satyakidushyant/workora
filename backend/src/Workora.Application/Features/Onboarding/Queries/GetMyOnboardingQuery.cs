using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>The signed-in employee's onboarding.</summary>
public record GetMyOnboardingQuery : IRequest<ApiResponse<EmployeeOnboardingDto>>;
