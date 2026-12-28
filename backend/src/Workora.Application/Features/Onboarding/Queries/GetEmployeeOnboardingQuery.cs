using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>An employee's onboarding, for HR and the employee's manager.</summary>
public record GetEmployeeOnboardingQuery(Guid EmployeeId) : IRequest<ApiResponse<EmployeeOnboardingDto>>;
