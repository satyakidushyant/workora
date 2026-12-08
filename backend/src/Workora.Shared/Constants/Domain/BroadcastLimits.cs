namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of platform broadcasts to TenantAdmins (FR-37.5).</summary>
public static class BroadcastLimits
{
    /// <summary>Longest title; it is also the email subject.</summary>
    public const int TitleMaxLength = 150;

    /// <summary>Longest message: as long as a notification can be, so the bell and the email say the same.</summary>
    public const int MessageMaxLength = NotificationLimits.MessageMaxLength;

    /// <summary>Most organizations that can be picked one by one.</summary>
    public const int MaxOrganizations = 500;

    /// <summary>Largest page of the sent list.</summary>
    public const int MaxPageSize = 50;
}

