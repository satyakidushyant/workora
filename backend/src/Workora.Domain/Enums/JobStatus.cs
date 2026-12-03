namespace Workora.Domain.Enums;

/// <summary>
/// Publishing state of a job posting.
/// </summary>
public enum JobStatus
{
    /// <summary>
    /// Being written; not open to candidates.
    /// </summary>
    Draft = 1,

    /// <summary>
    /// Open: candidates can be added.
    /// </summary>
    Published = 2,

    /// <summary>
    /// Closed: no new candidates.
    /// </summary>
    Closed = 3,

    /// <summary>
    /// Paused: no new candidates, the pipeline carries on.
    /// </summary>
    OnHold = 4
}
