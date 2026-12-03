using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Commands;

/// <summary>
/// Command to verify an onboarding item for an employee.
/// </summary>
public record VerifyOnboardingItemCommand(
    int EmployeeId,
    int ChecklistId) : IRequest<ApiResponse<bool>>;
