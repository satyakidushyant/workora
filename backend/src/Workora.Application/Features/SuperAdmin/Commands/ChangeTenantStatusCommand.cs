using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.Common;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Suspends, reactivates or cancels an organization.
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="Action">The action.</param>
/// <param name="Reason">Optional reason (shown to the organization for a suspension).</param>
public record ChangeTenantStatusCommand(Guid TenantUuid, TenantStatusAction Action, string? Reason = null) : IRequest<ApiResponse<TenantProfileDto>>;
