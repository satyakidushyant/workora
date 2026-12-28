using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Notifications.DTOs;

/// <summary>One notification of the signed-in user.</summary>
public record NotificationDto(Guid Id, string Title, string Message, NotificationType Type, string? ActionUrl, bool IsRead,
    DateTimeOffset? ReadAt, DateTimeOffset CreatedAt)
{
    /// <summary>Builds the DTO from the entity.</summary>
    public static NotificationDto From(Notification n) =>
        new(n.Uuid, n.Title, n.Message, n.Type, n.ActionUrl, n.IsRead, n.ReadAt, n.CreatedAt);
}
