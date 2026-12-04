namespace Workora.Application.Features.Notifications.DTOs;

/// <summary>A page of notifications with the unread count for the badge.</summary>
public record NotificationPageDto(IReadOnlyList<NotificationDto> Items, int TotalCount, int PageNumber, int PageSize, int UnreadCount);
