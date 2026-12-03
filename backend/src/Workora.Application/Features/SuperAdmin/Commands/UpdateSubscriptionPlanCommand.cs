using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Command to update an existing platform subscription plan.
/// </summary>
public record UpdateSubscriptionPlanCommand(
    int Id,
    string Name,
    string Description,
    decimal Price,
    int MaxEmployees,
    SubscriptionBillingCycle BillingCycle,
    bool IsActive = true,
    int? MaxCompanies = null,
    int? TrialDays = null,
    bool? IsPublic = null,
    List<string>? Modules = null) : IRequest<ApiResponse<SubscriptionPlanDto>>;
