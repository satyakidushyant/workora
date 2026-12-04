namespace Workora.Domain.Enums;

/// <summary>
/// Where an employee's onboarding stands.
/// </summary>
public enum OnboardingStatus
{
    /// <summary>Items are still open.</summary>
    InProgress = 1,

    /// <summary>Every item is done or waived.</summary>
    Completed = 2,

    /// <summary>Stopped (for example, the joiner did not join).</summary>
    Cancelled = 3
}
