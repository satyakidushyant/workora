namespace Workora.Domain.Enums;

/// <summary>
/// Whether HR has checked a document.
/// </summary>
public enum DocumentStatus
{
    /// <summary>Handed in by the employee, waiting for HR.</summary>
    Submitted = 1,

    /// <summary>Checked by HR, or uploaded by HR.</summary>
    Verified = 2,

    /// <summary>Sent back by HR with a reason; the employee hands in a new one.</summary>
    Rejected = 3
}
