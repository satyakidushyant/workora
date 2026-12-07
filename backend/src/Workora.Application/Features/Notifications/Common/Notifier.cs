using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>Default <see cref="INotifier"/>.</summary>
public class Notifier : INotifier
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<Notifier> _logger;

    /// <summary>Initializes a new instance of the notifier.</summary>
    public Notifier(INotificationRepository notifications, IUserRepository users, ICurrentUserService currentUser, IDateTimeProvider clock,
        ILogger<Notifier> logger)
    {
        _notifications = notifications;
        _users = users;
        _currentUser = currentUser;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task NotifyAsync(NotificationRecipients to, NotificationContent content, CancellationToken cancellationToken)
    {
        try
        {
            var userIds = new HashSet<int>();
            if (to.EmployeeIds.Count > 0)
            {
                userIds.UnionWith(await _notifications.GetUserIdsOfEmployeesAsync(to.EmployeeIds.Distinct().ToList(), cancellationToken));
            }

            if (to.Permission != null && to.CompanyId.HasValue)
            {
                var holders = await _notifications.GetUserIdsWithPermissionAsync(to.Permission, to.CompanyId.Value, cancellationToken);
                if (to.PreferEmployees)
                {
                    // The named employees only if they can act; otherwise everyone who can.
                    userIds.IntersectWith(holders);
                    if (userIds.Count == 0) userIds.UnionWith(holders);
                }
                else
                {
                    userIds.UnionWith(holders);
                }
            }

            if (!to.IncludeActor && _currentUser.UserId.HasValue)
            {
                var me = await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken);
                if (me != null) userIds.Remove(me.Id);
            }

            var now = _clock.UtcNow;
            foreach (var userId in userIds)
            {
                await _notifications.AddAsync(Notification.Create(userId, content.Title, content.Message, content.Type, content.ActionUrl, now), cancellationToken);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, "Notifications for \"{Title}\" could not be prepared and were skipped.", content.Title);
        }
    }
}
