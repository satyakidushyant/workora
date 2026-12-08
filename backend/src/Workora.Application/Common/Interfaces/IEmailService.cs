namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Puts Workora's emails in the outbox; the background sender delivers them (FR-37.2). Each call saves the outbox at once.
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Sends a password reset email containing a reset link.
    /// </summary>
    /// <param name="toEmail">The recipient's email address.</param>
    /// <param name="resetLink">The secure password reset link.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a welcome email to newly registered users.
    /// </summary>
    /// <param name="toEmail">The recipient's email address.</param>
    /// <param name="name">The recipient's name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task SendWelcomeEmailAsync(string toEmail, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a candidate the link to their offer letter, from the company and in its wording.
    /// </summary>
    /// <param name="companyId">The company making the offer.</param>
    /// <param name="toEmail">The candidate's email address.</param>
    /// <param name="candidateName">The candidate's name.</param>
    /// <param name="link">The offer link.</param>
    /// <param name="expiresAt">When the link stops working.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task SendOfferLetterEmailAsync(int companyId, string toEmail, string candidateName, string link, DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
