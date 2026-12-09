namespace Workora.Infrastructure.Push;

/// <summary>Browser push (section <c>Push</c>, FR-37.2). Without both VAPID keys push is off.</summary>
public sealed class PushSettings
{
    public const string SectionName = "Push";

    /// <summary>The VAPID public key (base64url, uncompressed P-256 point).</summary>
    public string? PublicKey { get; set; }

    /// <summary>The VAPID private key (base64url, 32 bytes). Keep it secret.</summary>
    public string? PrivateKey { get; set; }

    /// <summary>Who push services may contact about these messages: a mailto: or https: address.</summary>
    public string Subject { get; set; } = "mailto:support@workora.com";

    /// <summary>
    /// The push services Workora posts to (host names; "*.example.com" for any sub-domain). Browsers' own services by default,
    /// so a subscription cannot make the server call any other address.
    /// </summary>
    public string[] AllowedHosts { get; set; } =
    {
        "fcm.googleapis.com", "updates.push.services.mozilla.com", "push.services.mozilla.com", "*.notify.windows.com",
        "web.push.apple.com", "*.push.apple.com",
    };

    /// <summary>For testing only: also accept http:// addresses on this computer (localhost, 127.0.0.1).</summary>
    public bool AllowLoopback { get; set; }

    /// <summary>Seconds to wait for a push service.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
