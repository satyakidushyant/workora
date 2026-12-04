namespace Workora.Domain.Enums;

/// <summary>Who answers for a clearance step.</summary>
public enum ExitClearanceArea
{
    /// <summary>The reporting manager (ticked by HR).</summary>
    Manager = 1,

    /// <summary>IT and access (ticked by HR).</summary>
    It = 2,

    /// <summary>Finance: ticked by HR or finance.</summary>
    Finance = 3,

    /// <summary>HR.</summary>
    Hr = 4
}
