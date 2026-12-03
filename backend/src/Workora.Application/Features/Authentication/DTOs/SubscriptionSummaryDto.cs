namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>
/// The subscription facts the UI needs for banners (trial end, grace, read-only).
/// </summary>
/// <param name="PlanCode">The plan code.</param>
/// <param name="PlanName">The plan name.</param>
/// <param name="Status">Trial, Active, PastDue, Cancelled or Expired.</param>
/// <param name="EndDate">End of the trial or paid period.</param>
/// <param name="GraceUntil">Last day of the grace period.</param>
/// <param name="SeatLimit">The seat limit.</param>
/// <param name="CompanyLimit">The company limit.</param>
/// <param name="IsReadOnly">Whether writes are blocked (402 SUBSCRIPTION_EXPIRED).</param>
public sealed record SubscriptionSummaryDto(
    string PlanCode,
    string PlanName,
    string Status,
    DateOnly? EndDate,
    DateOnly? GraceUntil,
    int SeatLimit,
    int CompanyLimit,
    bool IsReadOnly);
