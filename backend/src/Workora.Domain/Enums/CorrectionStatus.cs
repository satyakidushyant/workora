namespace Workora.Domain.Enums;

/// <summary>
/// Status of an attendance correction request.
/// </summary>
public enum CorrectionStatus
{
    /// <summary>
    /// Pending manager review.
    /// </summary>
    Pending = 1,

    /// <summary>
    /// Correction request approved and attendance amended.
    /// </summary>
    Approved = 2,

    /// <summary>
    /// Correction request rejected.
    /// </summary>
    Rejected = 3,

    /// <summary>
    /// The manager approved; HR still has to (only when the company has HR confirm corrections).
    /// </summary>
    ManagerApproved = 4,

    /// <summary>
    /// Withdrawn by the employee before it was decided (FR-APPR.3).
    /// </summary>
    Withdrawn = 5
}
