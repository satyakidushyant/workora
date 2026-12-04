namespace Workora.Application.Features.Notifications.Common;

/// <summary>
/// Adds in-app notifications to the unit of work; they are stored by the caller's own save, so a notification exists only
/// if the action it tells about was saved.
/// </summary>
public interface INotifier
{
    /// <summary>
    /// Queues one notification per recipient. It never fails the caller: a problem finding recipients is logged and skipped.
    /// </summary>
    Task NotifyAsync(NotificationRecipients to, NotificationContent content, CancellationToken cancellationToken);
}
