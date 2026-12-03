namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for infrastructure services.</summary>
public static class InfrastructureLogMessages
{
    public const string SendingPasswordResetEmailToLink = "Sending password reset email to {Email}. Link: {Link}";
    public const string SendingWelcomeEmailTo = "Sending welcome email to {Email}";
    public const string SendingOfferLetterEmailTo = "Sending offer letter email to {Email}; link valid until {ExpiresAt}";
}
