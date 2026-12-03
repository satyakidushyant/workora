using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Queries;

/// <summary>
/// Query to retrieve all available SaaS subscription plans.
/// </summary>
public record GetSubscriptionPlansQuery : IRequest<ApiResponse<IReadOnlyList<SubscriptionPlanDto>>>;
