namespace Workora.Domain.Enums;

/// <summary>
/// Where one onboarding item stands.
/// </summary>
public enum OnboardingItemStatus
{
    /// <summary>Not done yet.</summary>
    Pending = 1,

    /// <summary>A document was handed in and waits for HR to check it.</summary>
    Submitted = 2,

    /// <summary>Done (for a document: checked by HR).</summary>
    Done = 3,

    /// <summary>Not needed for this joiner (optional items only).</summary>
    Waived = 4
}
