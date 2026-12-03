using Workora.Domain.Enums;

namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Cached facts of a tenant's current subscription.
/// </summary>
public sealed record TenantPlanInfo(
    int PlanId,
    string PlanCode,
    string PlanName,
    SubscriptionStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? GraceUntil,
    int SeatLimit,
    int CompanyLimit);
