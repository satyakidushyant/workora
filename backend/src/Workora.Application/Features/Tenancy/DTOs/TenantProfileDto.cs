namespace Workora.Application.Features.Tenancy.DTOs;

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

    /// <summary>Gets or sets when the organization was cancelled.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    /// <summary>Gets or sets when a cancelled organization's data will be deleted automatically (FR-02.9).</summary>
    public DateTimeOffset? PurgeDueAt { get; set; }

    /// <summary>Gets or sets when the organization's data was deleted.</summary>
    public DateTimeOffset? DataPurgedAt { get; set; }

    /// <summary>Gets or sets the subscription and usage.</summary>
    public TenantSubscriptionDto Subscription { get; set; } = new();
}
