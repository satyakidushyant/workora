using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>Starts an employee's onboarding from the checklist; the joining date defaults to the hire date.</summary>
public record StartOnboardingCommand(Guid EmployeeId, DateOnly? StartDate) : IRequest<ApiResponse<OnboardingDetailDto>>;
