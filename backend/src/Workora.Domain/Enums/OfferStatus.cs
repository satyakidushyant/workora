namespace Workora.Domain.Enums;

/// <summary>
/// Status of a job offer.
/// </summary>
public enum OfferStatus
{
    /// <summary>
    /// Being prepared; the candidate has not seen it.
    /// </summary>
    Draft = 1,

    /// <summary>
    /// Sent; waiting for the candidate's answer.
    /// </summary>
    Sent = 2,

    /// <summary>
    /// Accepted by the candidate.
    /// </summary>
    Accepted = 3,

    /// <summary>
    /// Declined by the candidate.
    /// </summary>
    Declined = 4,

    /// <summary>
    /// Withdrawn by the company.
    /// </summary>
    Withdrawn = 5,

    /// <summary>
    /// Sent, but the link lapsed before an answer (shown, never stored).
    /// </summary>
    Expired = 6
}
