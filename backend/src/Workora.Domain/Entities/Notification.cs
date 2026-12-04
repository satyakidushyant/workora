using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents an in-app notification delivered to a user.
/// </summary>
public class Notification : TenantOptionalEntity
{
    /// <summary>
    /// Foreign key identifier for the recipient user.
    /// </summary>
    public int UserId { get; private set; }

    /// <summary>
    /// Navigation property to the recipient user.
    /// </summary>
    public User User { get; private set; } = null!;

    /// <summary>
    /// Title header of the notification.
    /// </summary>
    public string Title { get; private set; } = null!;

    /// <summary>
    /// Message body content.
    /// </summary>
    public string Message { get; private set; } = null!;

    /// <summary>
    /// Type categorization.
    /// </summary>
    public NotificationType Type { get; private set; } = NotificationType.Info;

    /// <summary>
    /// Optional deep-link URL or UI route to navigate when clicked.
    /// </summary>
    public string? ActionUrl { get; private set; }

    /// <summary>
    /// Indicates whether the recipient has read the notification.
    /// </summary>
    public bool IsRead { get; private set; }

    /// <summary>
    /// Timestamp when notification was read.
    /// </summary>
    public DateTimeOffset? ReadAt { get; private set; }

    /// <summary>
    /// Timestamp when notification was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Notification() { }

    /// <summary>
    /// Creates a notification for a user. Text longer than the column is cut so a notification never fails the save it rides on.
    /// </summary>
    public static Notification Create(int userId, string title, string message, NotificationType type, string? actionUrl, DateTimeOffset createdAt)
    {
        return new Notification
        {
            UserId = userId,
            Title = Cut(title.Trim(), NotificationLimits.TitleMaxLength),
            Message = Cut(message.Trim(), NotificationLimits.MessageMaxLength),
            Type = type,
            ActionUrl = string.IsNullOrWhiteSpace(actionUrl) || actionUrl.Length > NotificationLimits.ActionUrlMaxLength ? null : actionUrl,
            IsRead = false,
            CreatedAt = createdAt,
            IsActive = true
        };
    }

    /// <summary>
    /// Marks the notification as read; reading it again keeps the first time.
    /// </summary>
    public void MarkAsRead(DateTimeOffset at)
    {
        if (IsRead) return;
        IsRead = true;
        ReadAt = at;
    }

    private static string Cut(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "\u2026";
}
