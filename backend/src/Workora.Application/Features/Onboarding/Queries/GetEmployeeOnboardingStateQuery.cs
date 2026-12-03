using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Queries;

/// <summary>
/// Query to retrieve the onboarding state for a specific employee.
/// </summary>
public record GetEmployeeOnboardingStateQuery(int EmployeeId) : IRequest<ApiResponse<EmployeeOnboardingStateDto>>;
