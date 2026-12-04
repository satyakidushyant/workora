namespace Workora.Domain.Enums;

/// <summary>
/// Who does an onboarding item.
/// </summary>
public enum OnboardingOwner
{
    /// <summary>HR.</summary>
    Hr = 1,

    /// <summary>IT (accounts, laptop).</summary>
    It = 2,

    /// <summary>Admin and facilities (ID card, desk).</summary>
    Admin = 3,

    /// <summary>The new joiner's reporting manager.</summary>
    Manager = 4,

    /// <summary>The new joiner.</summary>
    Employee = 5
}
