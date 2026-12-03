namespace Workora.Domain.Enums;

/// <summary>
/// What the lifecycle job must do with a tenant after checking its subscription dates.
/// </summary>
public enum SubscriptionTransition
{
    /// <summary>Nothing changes.</summary>
    None = 0,

    /// <summary>The trial ended: subscription and tenant become Expired.</summary>
    Expire = 1,

    /// <summary>The paid period ended: subscription and tenant become PastDue until the grace date.</summary>
    PastDue = 2,

    /// <summary>The grace period ended: the tenant is suspended.</summary>
    Suspend = 3
}
