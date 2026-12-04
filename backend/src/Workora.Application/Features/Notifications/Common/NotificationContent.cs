using Workora.Domain.Enums;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>What a notification says and where it leads.</summary>
public sealed record NotificationContent(string Title, string Message, NotificationType Type, string? ActionUrl);
