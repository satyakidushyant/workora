namespace Workora.Domain.Enums;

/// <summary>
/// A change to one onboarding item.
/// </summary>
public enum OnboardingItemMove
{
    /// <summary>Mark done (for a document: accept it).</summary>
    Complete = 1,

    /// <summary>Return a handed-in document with a reason.</summary>
    SendBack = 2,

    /// <summary>Mark an optional item as not needed, with a reason.</summary>
    Waive = 3,

    /// <summary>Open a done or waived item again.</summary>
    Reopen = 4
}
