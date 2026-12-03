using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Command to delete a platform subscription plan.
/// </summary>
public record DeleteSubscriptionPlanCommand(int Id) : IRequest<ApiResponse<bool>>;
