using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>Default <see cref="INotifier"/>.</summary>
public class Notifier : INotifier
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<Notifier> _logger;
    private readonly IEmployeeRepository _employees;
    private readonly ITenantContext _tenant;
    private readonly ICompanySettings _settings;
    private readonly IEmailOutbox _emails;
    private readonly IAppLinkBuilder _links;

    /// <summary>Initializes a new instance of the notifier.</summary>
    public Notifier(INotificationRepository notifications, IUserRepository users, ICurrentUserService currentUser, IDateTimeProvider clock,
        ILogger<Notifier> logger, IEmployeeRepository employees, ITenantContext tenant, ICompanySettings settings, IEmailOutbox emails,
        IAppLinkBuilder links)
    {
        _employees = employees;
        _tenant = tenant;
        _settings = settings;
        _emails = emails;
        _links = links;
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
                var holders = to.RoleId is int roleId
                    ? await _notifications.GetUserIdsWithRoleAsync(roleId, to.Permission, to.CompanyId.Value, cancellationToken)
                    : await _notifications.GetUserIdsWithPermissionAsync(to.Permission, to.CompanyId.Value, cancellationToken);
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

            if (userIds.Count > 0) await EmailAsync(to, content, userIds, cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, "Notifications for \"{Title}\" could not be prepared and were skipped.", content.Title);
        }
    }

    /// <summary>
    /// Emails the notification too (FR-37.2) when the company's email notifications are on: from the company named by the recipients,
    /// else the active one, else the first named employee's. A failure here leaves the in-app notifications in place.
    /// </summary>
    private async Task EmailAsync(NotificationRecipients to, NotificationContent content, IReadOnlyCollection<int> userIds, CancellationToken cancellationToken)
    {
        try
        {
            var companyId = to.CompanyId ?? _tenant.CompanyId;
            if (companyId == null && to.EmployeeIds.Count > 0)
            {
                companyId = (await _employees.GetByIdAsync(to.EmployeeIds.First(), cancellationToken))?.CompanyId;
            }

            if (companyId is not int id || await _settings.GetAsync(id, CompanySettingCatalog.EmailNotifications, cancellationToken) != 1m) return;

            var link = _links.App(string.IsNullOrWhiteSpace(content.ActionUrl) ? "/app" : content.ActionUrl);
            foreach (var contact in await _notifications.GetContactsAsync(userIds, cancellationToken))
            {
                await _emails.QueueAsync(new EmailDraft(EmailKind.Notification, contact.Email, contact.Name, id, new Dictionary<string, string>
                {
                    ["name"] = contact.Name,
                    ["title"] = content.Title,
                    ["message"] = content.Message,
                    ["link"] = link,
                }), cancellationToken);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, EmailLogMessages.NotificationEmailsSkipped, content.Title);
        }
    }
}
