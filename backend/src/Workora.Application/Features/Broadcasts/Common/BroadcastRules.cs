using Workora.Domain.Enums;

namespace Workora.Application.Features.Broadcasts.Common;

/// <summary>How a platform broadcast reaches TenantAdmins (FR-37.5).</summary>
public static class BroadcastRules
{
    /// <summary>The look of the in-app notification for a kind of notice.</summary>
    public static NotificationType NotificationTypeOf(BroadcastKind kind) => kind switch
    {
        BroadcastKind.Maintenance => NotificationType.Warning,
        BroadcastKind.Important => NotificationType.Alert,
        _ => NotificationType.Info,
    };

    /// <summary>The notification title: the kind in front, so a maintenance notice reads as one in the bell.</summary>
    public static string NotificationTitle(BroadcastKind kind, string title) => kind switch
    {
        BroadcastKind.Maintenance => $"Maintenance: {title.Trim()}",
        BroadcastKind.Important => $"Important: {title.Trim()}",
        _ => title.Trim(),
    };

    /// <summary>The chosen organizations, each once; null when sending to all.</summary>
    public static IReadOnlyCollection<Guid>? Chosen(bool allOrganizations, IEnumerable<Guid>? uuids) =>
        allOrganizations ? null : (uuids ?? Array.Empty<Guid>()).Where(u => u != Guid.Empty).Distinct().ToList();
}

