namespace Workora.Domain.Enums;

/// <summary>
/// Review state of an investment declaration.
/// </summary>
public enum TaxDeclarationStatus
{
    /// <summary>Submitted by the employee, waiting for HR.</summary>
    Submitted = 1,

    /// <summary>Checked and accepted by HR. The employee can no longer change it.</summary>
    Verified = 2,

    /// <summary>Sent back by HR; the employee can correct and submit again.</summary>
    Rejected = 3
}
