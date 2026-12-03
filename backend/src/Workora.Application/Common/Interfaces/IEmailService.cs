namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Service for sending emails.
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
    /// Sends a candidate the link to their offer letter.
    /// </summary>
    /// <param name="toEmail">The candidate's email address.</param>
    /// <param name="candidateName">The candidate's name.</param>
    /// <param name="companyName">The company making the offer.</param>
    /// <param name="link">The offer link.</param>
    /// <param name="expiresAt">When the link stops working.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task SendOfferLetterEmailAsync(string toEmail, string candidateName, string companyName, string link, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
}
