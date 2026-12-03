using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Command to create a new platform subscription plan.
/// </summary>
public record CreateSubscriptionPlanCommand(
    string Name,
    string Description,
    decimal Price,
    int MaxEmployees,
    SubscriptionBillingCycle BillingCycle,
    string? Code = null,
    int MaxCompanies = 1,
    int TrialDays = 14,
    bool IsPublic = true,
    List<string>? Modules = null) : IRequest<ApiResponse<SubscriptionPlanDto>>;
