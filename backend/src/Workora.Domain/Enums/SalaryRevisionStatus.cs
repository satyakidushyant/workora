namespace Workora.Domain.Enums;

/// <summary>Where a salary revision is: manager, then HR, then finance.</summary>
public enum SalaryRevisionStatus
{
    /// <summary>Proposed; HR reviews it next.</summary>
    PendingHr = 1,

    /// <summary>HR sent it on (or HR proposed it); finance decides.</summary>
    PendingFinance = 2,

    /// <summary>Finance approved it and the new salary is in place from its date.</summary>
    Approved = 3,

    /// <summary>HR or finance rejected it.</summary>
    Rejected = 4,

    /// <summary>The proposer withdrew it.</summary>
    Cancelled = 5
}
