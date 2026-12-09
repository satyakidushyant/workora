namespace Workora.Infrastructure.Sms;

/// <summary>How text messages leave this Workora (section <c>Sms</c>).</summary>
public sealed class SmsDeliverySettings
{
    public const string SectionName = "Sms";

    /// <summary><c>Http</c> (a text message service), <c>Folder</c> (one file per text, for testing) or <c>Log</c> (not delivered).</summary>
    public string Delivery { get; set; } = "Log";

    /// <summary>Where <c>Folder</c> writes the texts.</summary>
    public string? FolderDirectory { get; set; }

    /// <summary>The text message service <c>Http</c> posts to.</summary>
    public SmsHttpSettings Http { get; set; } = new();
}

/// <summary>
/// A text message service reached over HTTPS: Workora posts {"to", "from", "text", "reference"} as JSON
/// with the API key as a bearer token, and any 2xx answer counts as sent.
/// </summary>
public sealed class SmsHttpSettings
{
    /// <summary>The service's address for sending one text.</summary>
    public string? Url { get; set; }

    /// <summary>The key sent as <c>Authorization: Bearer</c>; leave empty when the service needs none.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The sender id or number texts come from, when the service needs one.</summary>
    public string? From { get; set; }

    /// <summary>Seconds to wait for the service.</summary>
    public int TimeoutSeconds { get; set; } = 15;
}
