namespace Workora.Domain.Enums;

/// <summary>
/// A document the new joiner hands in during onboarding (FR-14.4).
/// </summary>
public enum OnboardingDocument
{
    /// <summary>Aadhaar card.</summary>
    Aadhaar = 1,

    /// <summary>PAN card.</summary>
    Pan = 2,

    /// <summary>Passport-size photo.</summary>
    Photo = 3,

    /// <summary>Education certificates.</summary>
    Education = 4,

    /// <summary>Cancelled cheque or bank statement.</summary>
    BankProof = 5,

    /// <summary>Any other document.</summary>
    Other = 6
}
