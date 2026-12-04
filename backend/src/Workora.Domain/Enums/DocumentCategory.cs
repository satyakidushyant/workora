namespace Workora.Domain.Enums;

/// <summary>
/// What a document is (FR-34.3).
/// </summary>
public enum DocumentCategory
{
    /// <summary>Aadhaar card.</summary>
    Aadhaar = 1,

    /// <summary>PAN card.</summary>
    Pan = 2,

    /// <summary>Passport.</summary>
    Passport = 3,

    /// <summary>Photograph.</summary>
    Photo = 4,

    /// <summary>Education certificates and mark sheets.</summary>
    Education = 5,

    /// <summary>Experience and relieving letters from earlier employers.</summary>
    Experience = 6,

    /// <summary>Cancelled cheque or bank statement.</summary>
    BankProof = 7,

    /// <summary>Offer letter, appointment letter, agreement.</summary>
    Contract = 8,

    /// <summary>Visa or work permit.</summary>
    Visa = 9,

    /// <summary>Driving or other licence, including company licences.</summary>
    Licence = 10,

    /// <summary>Certificates: professional, registration, compliance.</summary>
    Certificate = 11,

    /// <summary>Insurance policies.</summary>
    Insurance = 12,

    /// <summary>Anything else.</summary>
    Other = 13
}
