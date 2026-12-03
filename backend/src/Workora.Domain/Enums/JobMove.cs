namespace Workora.Domain.Enums;

/// <summary>
/// A change to a job posting's state.
/// </summary>
public enum JobMove
{
    /// <summary>
    /// Open a draft or a posting on hold.
    /// </summary>
    Publish = 1,

    /// <summary>
    /// Pause an open posting.
    /// </summary>
    Hold = 2,

    /// <summary>
    /// Close the posting.
    /// </summary>
    Close = 3,

    /// <summary>
    /// Reopen a closed posting.
    /// </summary>
    Reopen = 4
}
