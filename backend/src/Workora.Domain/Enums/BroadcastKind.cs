namespace Workora.Domain.Enums;

/// <summary>What a platform broadcast is about; it sets how the notification looks.</summary>
public enum BroadcastKind
{
    /// <summary>News or information.</summary>
    Info = 1,

    /// <summary>Planned maintenance or downtime.</summary>
    Maintenance = 2,

    /// <summary>Something admins must act on.</summary>
    Important = 3
}

