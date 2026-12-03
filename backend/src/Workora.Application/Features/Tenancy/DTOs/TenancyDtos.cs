namespace Workora.Application.Features.Tenancy.DTOs;

/// <summary>
/// A tenant's current subscription with usage and effective modules.
/// </summary>
public sealed class TenantSubscriptionDto
{
    /// <summary>Gets or sets the plan id.</summary>
    public int? PlanId { get; set; }

    /// <summary>Gets or sets the plan code.</summary>
    public string? PlanCode { get; set; }

    /// <summary>Gets or sets the plan name.</summary>
    public string? PlanName { get; set; }

    /// <summary>Gets or sets the subscription status (Trial, Active, PastDue, Cancelled, Expired); null without a subscription.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets the start date.</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>Gets or sets the end of the trial or paid period.</summary>
    public DateOnly? EndDate { get; set; }

    /// <summary>Gets or sets the last day of the grace period.</summary>
    public DateOnly? GraceUntil { get; set; }

    /// <summary>Gets or sets the seat limit.</summary>
    public int? SeatLimit { get; set; }

    /// <summary>Gets or sets the seats in use.</summary>
    public int SeatsUsed { get; set; }

    /// <summary>Gets or sets the company limit.</summary>
    public int? CompanyLimit { get; set; }

    /// <summary>Gets or sets the companies in use.</summary>
    public int CompaniesUsed { get; set; }

    /// <summary>Gets or sets a value indicating whether the organization is read-only (expired or grace over).</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Gets or sets the effective module codes.</summary>
    public List<string> Modules { get; set; } = new();

    /// <summary>Gets or sets the per-tenant module overrides.</summary>
    public List<ModuleOverrideDto> Overrides { get; set; } = new();
}

/// <summary>
/// A per-tenant module add-on (enabled) or removal (disabled).
/// </summary>
/// <param name="ModuleCode">The module code.</param>
/// <param name="IsEnabled">True to add, false to remove.</param>
public sealed record ModuleOverrideDto(string ModuleCode, bool IsEnabled);

/// <summary>
/// The organization (tenant) profile seen by its own users.
/// </summary>
public sealed class TenantProfileDto
{
    /// <summary>Gets or sets the tenant uuid.</summary>
    public Guid Uuid { get; set; }

    /// <summary>Gets or sets the code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Gets or sets the display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the legal name.</summary>
    public string? LegalName { get; set; }

    /// <summary>Gets or sets the contact email.</summary>
    public string PrimaryEmail { get; set; } = string.Empty;

    /// <summary>Gets or sets the phone.</summary>
    public string? Phone { get; set; }

    /// <summary>Gets or sets the country code.</summary>
    public string CountryCode { get; set; } = "IN";

    /// <summary>Gets or sets the time zone.</summary>
    public string TimeZone { get; set; } = "Asia/Kolkata";

    /// <summary>Gets or sets the lifecycle status.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Gets or sets the reason the tenant was suspended.</summary>
    public string? SuspendedReason { get; set; }

    /// <summary>Gets or sets the subscription and usage.</summary>
    public TenantSubscriptionDto Subscription { get; set; } = new();
}

/// <summary>
/// One support-mode audit row shown to the tenant.
/// </summary>
/// <param name="Action">SupportAccess or SupportWrite.</param>
/// <param name="ActorEmail">The platform user's email.</param>
/// <param name="Details">Method, path, reason and write flag (JSON).</param>
/// <param name="IpAddress">The client IP address.</param>
/// <param name="Timestamp">When it happened.</param>
public sealed record SupportAccessLogDto(string Action, string? ActorEmail, string? Details, string? IpAddress, DateTimeOffset Timestamp);
