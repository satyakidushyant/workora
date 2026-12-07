namespace Workora.Domain.Enums;

/// <summary>
/// Where a shift swap request stands.
/// </summary>
public enum ShiftSwapStatus
{
    /// <summary>Waiting for the colleague to accept or decline.</summary>
    WithColleague = 1,

    /// <summary>The colleague accepted; waiting for HR.</summary>
    WithHr = 2,

    /// <summary>HR approved; the roster is swapped for the day.</summary>
    Approved = 3,

    /// <summary>The colleague declined.</summary>
    Declined = 4,

    /// <summary>HR rejected.</summary>
    Rejected = 5,

    /// <summary>The employee who asked withdrew it.</summary>
    Cancelled = 6
}
