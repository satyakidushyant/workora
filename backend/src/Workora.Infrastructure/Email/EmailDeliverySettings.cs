namespace Workora.Infrastructure.Email;

/// <summary>
/// How emails leave Workora (section <c>Email</c>). <c>Delivery</c>: <c>Log</c> (the default; nothing is delivered, the log says what
/// would have been), <c>Smtp</c> (a mail server) or <c>Pickup</c> (.eml files in <c>PickupDirectory</c>, for testing).
/// </summary>
public sealed class EmailDeliverySettings
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Email";

    /// <summary><c>Log</c>, <c>Smtp</c> or <c>Pickup</c>.</summary>
    public string Delivery { get; set; } = "Log";

    /// <summary>The address emails come from; the sender name is the company's.</summary>
    public string FromAddress { get; set; } = "no-reply@workora.com";

    /// <summary>Folder for <c>Pickup</c>.</summary>
    public string? PickupDirectory { get; set; }

    /// <summary>The mail server for <c>Smtp</c>.</summary>
    public SmtpServerSettings Smtp { get; set; } = new();
}

/// <summary>A mail server. Keep the password out of appsettings.json (user secrets or an environment variable).</summary>
public sealed class SmtpServerSettings
{
    /// <summary>Host name.</summary>
    public string? Host { get; set; }

    /// <summary>Port; 587 with STARTTLS by default.</summary>
    public int Port { get; set; } = 587;

    /// <summary>User name, if the server needs one.</summary>
    public string? UserName { get; set; }

    /// <summary>Password, if the server needs one.</summary>
    public string? Password { get; set; }

    /// <summary>Whether to use TLS.</summary>
    public bool EnableSsl { get; set; } = true;

    /// <summary>Seconds to wait for the server.</summary>
    public int TimeoutSeconds { get; set; } = 30;
}
