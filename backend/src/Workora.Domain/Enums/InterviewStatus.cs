namespace Workora.Domain.Enums;

/// <summary>
/// Status of an interview round.
/// </summary>
public enum InterviewStatus
{
    /// <summary>
    /// Scheduled; feedback not in yet.
    /// </summary>
    Scheduled = 1,

    /// <summary>
    /// Feedback submitted.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Cancelled.
    /// </summary>
    Cancelled = 3
}
