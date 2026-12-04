namespace Workora.Domain.Enums;

/// <summary>Where an exit is.</summary>
public enum ExitStatus
{
    /// <summary>The employee resigned; HR accepts it next.</summary>
    Submitted = 1,

    /// <summary>Accepted or started by HR; the clearance is being worked through.</summary>
    InClearance = 2,

    /// <summary>The employee has left.</summary>
    Completed = 3,

    /// <summary>Withdrawn by the employee (before acceptance) or by HR; the employee stays.</summary>
    Withdrawn = 4
}
