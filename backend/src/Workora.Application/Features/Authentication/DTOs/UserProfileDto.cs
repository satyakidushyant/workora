using System;
using System.Collections.Generic;

namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>
/// Data transfer object for the current authenticated user's profile and RBAC/PBAC context.
/// </summary>
/// <param name="Id">The globally unique identifier (UUID) of the user.</param>
/// <param name="Email">The user's corporate email address.</param>
/// <param name="FirstName">The user's first name.</param>
/// <param name="LastName">The user's last name.</param>
/// <param name="EmployeeId">The internal employee database identifier, if linked.</param>
/// <param name="Roles">The assigned system/security role names.</param>
/// <param name="Permissions">The discrete permission policy identifiers.</param>
/// <param name="UserId">The internal integer user account ID.</param>
/// <param name="TenantId">The tenant organization UUID context.</param>
/// <param name="CompanyId">The company ID the user or employee belongs to.</param>
/// <param name="CompanyName">The company name.</param>
/// <param name="CompanyCode">The short company code identifier.</param>
/// <param name="EmployeeCode">The employee alphanumeric code (e.g. EMP-2026-0001).</param>
/// <param name="DepartmentName">The department name of the employee.</param>
/// <param name="DesignationTitle">The designation/job title of the employee.</param>
public record UserProfileDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    int? EmployeeId,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    int? UserId = null,
    Guid? TenantId = null,
    int? CompanyId = null,
    string? CompanyName = null,
    string? CompanyCode = null,
    string? EmployeeCode = null,
    string? DepartmentName = null,
    string? DesignationTitle = null
)
{
    /// <summary>Gets "platform" or "tenant".</summary>
    public string UserType { get; init; } = "tenant";

    /// <summary>Gets the organization (tenant) the session works in, or null for platform users outside support mode.</summary>
    public TenantSummaryDto? Tenant { get; init; }

    /// <summary>Gets the active company of the session.</summary>
    public CompanySummaryDto? ActiveCompany { get; init; }

    /// <summary>Gets every company the user may switch to (default company first).</summary>
    public IReadOnlyList<CompanySummaryDto> Companies { get; init; } = Array.Empty<CompanySummaryDto>();

    /// <summary>Gets a value indicating whether a platform user is viewing a tenant in support mode.</summary>
    public bool SupportMode { get; init; }

    /// <summary>Gets a value indicating whether support mode allows changes.</summary>
    public bool SupportWriteAllowed { get; init; }

    /// <summary>Gets the organization's licensed module codes (empty for platform users outside support mode).</summary>
    public IReadOnlyList<string> Modules { get; init; } = Array.Empty<string>();

    /// <summary>Gets the organization's subscription summary, if any.</summary>
    public SubscriptionSummaryDto? Subscription { get; init; }
}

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

/// <summary>
/// The organization (tenant) of a session.
/// </summary>
public record TenantSummaryDto(Guid Uuid, string Code, string Name, string Status);

/// <summary>
/// A company in a session's company list.
/// </summary>
public record CompanySummaryDto(Guid Uuid, string Code, string Name, bool IsDefault);
