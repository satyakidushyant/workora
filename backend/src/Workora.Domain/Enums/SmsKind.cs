namespace Workora.Domain.Enums;

/// <summary>What a text message is for (FR-37.2).</summary>
public enum SmsKind
{
    /// <summary>A notification that is also texted.</summary>
    Notification = 1,

    /// <summary>A test text sent from the settings.</summary>
    Test = 2
}
