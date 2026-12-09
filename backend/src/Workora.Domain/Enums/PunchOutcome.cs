namespace Workora.Domain.Enums;

/// <summary>What happened to a received punch.</summary>
public enum PunchOutcome
{
    /// <summary>Counted in the employee's attendance for the day.</summary>
    Applied = 1,

    /// <summary>No employee of the company has this code.</summary>
    UnknownEmployee = 2,

    /// <summary>The punch falls before the employee joined or after they left.</summary>
    NotEmployed = 3,

    /// <summary>The punch is too old or in the future.</summary>
    OutOfRange = 4
}
