namespace Workora.Domain.Enums;

/// <summary>
/// Status of a tenant subscription (MultiTenancy_Architecture.md §8.1).
/// </summary>
public enum SubscriptionStatus
{
    /// <summary>Free trial.</summary>
    Trial = 1,

    /// <summary>Paid and current.</summary>
    Active = 2,

    /// <summary>Renewal missed; inside the grace period.</summary>
    PastDue = 3,

    /// <summary>Cancelled by the platform or the customer.</summary>
    Cancelled = 4,

    /// <summary>Trial ended without a paid plan.</summary>
    Expired = 5
}
