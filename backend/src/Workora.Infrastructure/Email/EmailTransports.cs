using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.Infrastructure.Email;

/// <summary>Picks the transport the settings ask for; <c>Smtp</c> without a host falls back to <c>Log</c>.</summary>
public static class EmailTransportFactory
{
    /// <summary>The transport for these settings.</summary>
    public static IEmailTransport Create(EmailDeliverySettings settings, ILoggerFactory loggers)
    {
        if (string.Equals(settings.Delivery, "Smtp", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(settings.Smtp.Host))
            return new SmtpEmailTransport(settings, pickup: false);
        if (string.Equals(settings.Delivery, "Pickup", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(settings.PickupDirectory))
            return new SmtpEmailTransport(settings, pickup: true);
        return new LogEmailTransport(loggers.CreateLogger<LogEmailTransport>());
    }
}

/// <summary>Sends through a mail server, or writes .eml files to a folder.</summary>
public sealed class SmtpEmailTransport : IEmailTransport
{
    private readonly EmailDeliverySettings _settings;
    private readonly bool _pickup;

    /// <summary>Initializes a new instance.</summary>
    public SmtpEmailTransport(EmailDeliverySettings settings, bool pickup)
    {
        _settings = settings;
        _pickup = pickup;
    }

    /// <inheritdoc />
    public string Mode => _pickup ? "Pickup" : "Smtp";

    /// <inheritdoc />
    public async Task SendAsync(EmailEnvelope email, CancellationToken cancellationToken = default)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, email.FromName, Encoding.UTF8),
            Subject = email.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = email.TextBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
        };
        message.To.Add(new MailAddress(email.To, email.ToName ?? string.Empty, Encoding.UTF8));
        if (!string.IsNullOrWhiteSpace(email.ReplyTo)) message.ReplyToList.Add(new MailAddress(email.ReplyTo));
        var html = AlternateView.CreateAlternateViewFromString(email.HtmlBody, Encoding.UTF8, "text/html");
        if (email.InlineImage is { } image)
        {
            html.LinkedResources.Add(new LinkedResource(new MemoryStream(image.Bytes), image.ContentType) { ContentId = image.ContentId });
        }

        message.AlternateViews.Add(html);
        message.Headers.Add("X-Workora-Kind", email.Kind);

        using var client = _pickup ? Pickup() : Server();
        await client.SendMailAsync(message, cancellationToken);
    }

    private SmtpClient Pickup()
    {
        Directory.CreateDirectory(_settings.PickupDirectory!);
        return new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = _settings.PickupDirectory };
    }

    private SmtpClient Server()
    {
        var smtp = _settings.Smtp;
        var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = smtp.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = Math.Max(1, smtp.TimeoutSeconds) * 1000,
        };
        if (!string.IsNullOrWhiteSpace(smtp.UserName)) client.Credentials = new NetworkCredential(smtp.UserName, smtp.Password);
        return client;
    }
}

/// <summary>Delivers nothing: logs who would have got which email (never its body, which may hold links).</summary>
public sealed class LogEmailTransport : IEmailTransport
{
    private readonly ILogger<LogEmailTransport> _logger;

    /// <summary>Initializes a new instance.</summary>
    public LogEmailTransport(ILogger<LogEmailTransport> logger) => _logger = logger;

    /// <inheritdoc />
    public string Mode => "Log";

    /// <inheritdoc />
    public Task SendAsync(EmailEnvelope email, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(EmailLogMessages.Logged, email.Kind, email.To, email.Subject);
        return Task.CompletedTask;
    }
}
