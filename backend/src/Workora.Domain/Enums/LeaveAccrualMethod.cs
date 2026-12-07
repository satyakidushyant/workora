namespace Workora.Domain.Enums;

/// <summary>
/// How a leave type's yearly quota is credited.
/// </summary>
public enum LeaveAccrualMethod
{
    /// <summary>The whole quota at the start of the year.</summary>
    Yearly = 1,

    /// <summary>A twelfth of the quota at the start of each month.</summary>
    Monthly = 2,
}
