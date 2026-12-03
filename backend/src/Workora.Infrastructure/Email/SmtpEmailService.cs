using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.Infrastructure.Email;

/// <summary>
/// Dummy implementation of <see cref="IEmailService"/> for local development.
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SmtpEmailService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    public SmtpEmailService(ILogger<SmtpEmailService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(InfrastructureLogMessages.SendingPasswordResetEmailToLink, toEmail, resetLink);
        // Implement real SMTP sending logic here (e.g. using MailKit)
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SendWelcomeEmailAsync(string toEmail, string name, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(InfrastructureLogMessages.SendingWelcomeEmailTo, toEmail);
        return Task.CompletedTask;
    }
}
