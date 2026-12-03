namespace Workora.Domain.Enums;

/// <summary>
/// A change to a candidate's stage made by a recruiter.
/// </summary>
public enum CandidateMove
{
    /// <summary>
    /// Move a new candidate to screening.
    /// </summary>
    Screen = 1,

    /// <summary>
    /// Shortlist for interviews.
    /// </summary>
    Shortlist = 2,

    /// <summary>
    /// Reject (needs a reason).
    /// </summary>
    Reject = 3,

    /// <summary>
    /// The candidate withdrew.
    /// </summary>
    Withdraw = 4,

    /// <summary>
    /// Bring a rejected or withdrawn candidate back to screening.
    /// </summary>
    Reconsider = 5
}
