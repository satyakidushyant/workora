using FluentValidation;
using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>
/// Changes an organization's plan, status (Trial or Active), period end and limits (platform billing).
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="PlanId">The plan.</param>
/// <param name="Status">"Active" (paid) or "Trial".</param>
/// <param name="EndDate">Last day of the period; null for open-ended.</param>
/// <param name="SeatLimit">Seat limit; the plan's when null.</param>
/// <param name="CompanyLimit">Company limit; the plan's when null.</param>
public record ChangeTenantSubscriptionCommand(
    Guid TenantUuid,
    int PlanId,
    string Status,
    DateOnly? EndDate,
    int? SeatLimit,
    int? CompanyLimit) : IRequest<ApiResponse<TenantProfileDto>>;
