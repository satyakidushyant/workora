namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of browser push notifications (FR-37.2).</summary>
public static class PushLimits
{
    /// <summary>Longest push service address kept.</summary>
    public const int EndpointMaxLength = 2048;

    /// <summary>Longest browser key kept (base64url; a P-256 key is 87 characters, the auth secret 22).</summary>
    public const int KeyMaxLength = 128;

    /// <summary>Length in bytes of the browser's public key (uncompressed P-256 point).</summary>
    public const int PublicKeyBytes = 65;

    /// <summary>Length in bytes of the browser's auth secret.</summary>
    public const int AuthSecretBytes = 16;

    /// <summary>Longest device name kept.</summary>
    public const int LabelMaxLength = 100;

    /// <summary>Most devices one person may get push notifications on.</summary>
    public const int MaxDevicesPerUser = 10;

    /// <summary>Longest title in a push message.</summary>
    public const int TitleMaxLength = 120;

    /// <summary>Longest text in a push message (the whole message must stay under the 4 KB push services take).</summary>
    public const int BodyMaxLength = 400;

    /// <summary>Seconds a push service keeps a message for a device that is offline.</summary>
    public const int TimeToLiveSeconds = 86_400;

    /// <summary>Messages waiting in memory before the oldest are dropped.</summary>
    public const int QueueCapacity = 2_000;

    /// <summary>Hours a VAPID token is valid (push services accept at most 24).</summary>
    public const int VapidTokenHours = 12;
}
