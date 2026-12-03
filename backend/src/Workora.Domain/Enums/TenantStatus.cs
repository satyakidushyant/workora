namespace Workora.Domain.Enums;

/// <summary>
/// Lifecycle states of a tenant (organization). See MultiTenancy_Architecture.md §9.1.
/// </summary>
public enum TenantStatus
{
    /// <summary>Being created; not usable yet.</summary>
    Provisioning = 0,

    /// <summary>Trial period.</summary>
    Trial = 1,

    /// <summary>Paid and active.</summary>
    Active = 2,

    /// <summary>Renewal missed; inside the grace period.</summary>
    PastDue = 3,

    /// <summary>Trial ended without a plan.</summary>
    Expired = 4,

    /// <summary>Suspended by the platform or after grace period.</summary>
    Suspended = 5,

    /// <summary>Cancelled; data kept for the retention period.</summary>
    Cancelled = 6
}
