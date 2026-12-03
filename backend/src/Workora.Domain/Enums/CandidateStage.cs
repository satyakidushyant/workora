namespace Workora.Domain.Enums;

/// <summary>
/// Recruitment stage of a candidate.
/// </summary>
public enum CandidateStage
{
    /// <summary>
    /// Added; not looked at yet.
    /// </summary>
    Applied = 1,

    /// <summary>
    /// Being screened.
    /// </summary>
    Screening = 2,

    /// <summary>
    /// Shortlisted; in interviews.
    /// </summary>
    Interview = 3,

    /// <summary>
    /// An offer has been sent.
    /// </summary>
    Offered = 4,

    /// <summary>
    /// Hired: an employee record was created.
    /// </summary>
    Hired = 5,

    /// <summary>
    /// Rejected by the company.
    /// </summary>
    Rejected = 6,

    /// <summary>
    /// Withdrew, or declined the offer.
    /// </summary>
    Withdrawn = 7
}
