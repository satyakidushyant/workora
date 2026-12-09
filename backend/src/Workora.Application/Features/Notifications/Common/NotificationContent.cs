using Workora.Domain.Enums;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>
/// What a notification says and where it leads. <paramref name="Text"/>: also texted to the recipient's mobile number
/// when the company texts notifications (FR-37.2).
/// </summary>
public sealed record NotificationContent(string Title, string Message, NotificationType Type, string? ActionUrl, bool Text = false);
