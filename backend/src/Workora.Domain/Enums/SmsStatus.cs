namespace Workora.Domain.Enums;

/// <summary>Where a text message is (FR-37.2).</summary>
public enum SmsStatus
{
    /// <summary>Waiting to be sent, or to be tried again.</summary>
    Pending = 1,

    /// <summary>Handed to the text message service.</summary>
    Sent = 2,

    /// <summary>Given up after the last attempt.</summary>
    Failed = 3
}
