namespace Workora.Domain.Enums;

/// <summary>
/// The interviewer's verdict on a round.
/// </summary>
public enum InterviewResult
{
    /// <summary>
    /// Move the candidate forward.
    /// </summary>
    Passed = 1,

    /// <summary>
    /// Do not move the candidate forward.
    /// </summary>
    Failed = 2,

    /// <summary>
    /// Undecided; needs another look.
    /// </summary>
    OnHold = 3
}
