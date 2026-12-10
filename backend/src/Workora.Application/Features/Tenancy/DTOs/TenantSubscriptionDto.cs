namespace Workora.Application.Features.Tenancy.DTOs;

/// <summary>
/// A tenant's current subscription with usage and effective modules.
/// </summary>
public sealed class TenantSubscriptionDto
{
    /// <summary>Gets or sets the plan uuid.</summary>
    public Guid? PlanUuid { get; set; }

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
