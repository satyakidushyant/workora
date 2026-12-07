namespace Workora.Domain.Enums;

/// <summary>Where a leave encashment request stands.</summary>
public enum LeaveEncashmentStatus
{
    /// <summary>Waiting for HR; the days are held in the balance.</summary>
    Pending = 1,

    /// <summary>Approved; the days are used and paid with the next payroll.</summary>
    Approved = 2,

    /// <summary>Rejected by HR; the days went back to the balance.</summary>
    Rejected = 3,

    /// <summary>Withdrawn by the employee; the days went back to the balance.</summary>
    Cancelled = 4
}
