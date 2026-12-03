namespace Workora.Domain.Enums;

/// <summary>
/// A change to an offer made by a recruiter.
/// </summary>
public enum OfferMove
{
    /// <summary>
    /// Send a draft offer with a fresh link.
    /// </summary>
    Send = 1,

    /// <summary>
    /// Send a sent offer again with a new link.
    /// </summary>
    Resend = 2,

    /// <summary>
    /// Withdraw a draft or sent offer.
    /// </summary>
    Withdraw = 3
}
