using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Push.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.TextMessages.Common;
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
    private readonly ISmsOutbox _texts;
    private readonly IPushSender _push;
    private readonly IPushQueue _pushQueue;
    private readonly IPushSubscriptionRepository _devices;

    /// <summary>Initializes a new instance of the notifier.</summary>
    public Notifier(INotificationRepository notifications, IUserRepository users, ICurrentUserService currentUser, IDateTimeProvider clock,
        ILogger<Notifier> logger, IEmployeeRepository employees, ITenantContext tenant, ICompanySettings settings, IEmailOutbox emails,
        IAppLinkBuilder links, ISmsOutbox texts, IPushSender push, IPushQueue pushQueue, IPushSubscriptionRepository devices)
    {
        _texts = texts;
        _push = push;
        _pushQueue = pushQueue;
        _devices = devices;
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
                    if (userIds.Count == 0)
                    {
                        userIds.UnionWith(to.FallbackPermission == null
                            ? holders
                            : await _notifications.GetUserIdsWithPermissionAsync(to.FallbackPermission, to.CompanyId.Value, cancellationToken));
                    }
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
            if (userIds.Count > 0 && content.Text) await TextAsync(to, content, userIds, cancellationToken);
            if (userIds.Count > 0 && _push.IsConfigured) await PushAsync(to, content, userIds, now, cancellationToken);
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
            if (await CompanyOfAsync(to, cancellationToken) is not int id
                || await _settings.GetAsync(id, CompanySettingCatalog.EmailNotifications, cancellationToken) != 1m) return;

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

    /// <summary>Texts the notification to each recipient with a usable mobile number, when the company texts notifications (FR-37.2).</summary>
    private async Task TextAsync(NotificationRecipients to, NotificationContent content, IReadOnlyCollection<int> userIds, CancellationToken cancellationToken)
    {
        try
        {
            if (await CompanyOfAsync(to, cancellationToken) is not int id
                || await _settings.GetAsync(id, CompanySettingCatalog.SmsNotifications, cancellationToken) != 1m) return;

            var mobiles = await _notifications.GetMobilesAsync(userIds, id, cancellationToken);
            if (mobiles.Count == 0) return;
            var body = SmsText.Compose(await _texts.CompanyNameAsync(id, cancellationToken), content.Title, content.Message);
            var sent = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mobile in mobiles)
            {
                if (SmsText.Number(mobile.Phone) is not string number || !sent.Add(number)) continue;
                await _texts.QueueAsync(id, SmsKind.Notification, number, mobile.Name, content.Title, body, cancellationToken);
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, SmsLogMessages.NotificationTextsSkipped, content.Title);
        }
    }

    /// <summary>Pushes the notification to every device of the recipients, unless the company turned push off (FR-37.2).</summary>
    private async Task PushAsync(NotificationRecipients to, NotificationContent content, IReadOnlyCollection<int> userIds, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await CompanyOfAsync(to, cancellationToken) is int id
                && await _settings.GetAsync(id, CompanySettingCatalog.PushNotifications, cancellationToken) != 1m) return;

            var devices = await _devices.ForUsersAsync(userIds, cancellationToken);
            if (devices.Count == 0) return;
            _pushQueue.Enqueue(new PushJob(devices.Select(d => new PushTarget(d.Id, d.Endpoint, d.P256dh, d.Auth)).ToList(),
                PushPayload.Create(content.Title, content.Message, content.ActionUrl, $"n-{now.ToUnixTimeMilliseconds()}")));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, PushLogMessages.NotificationPushSkipped, content.Title);
        }
    }

    /// <summary>The company the notification is about: the one named, the active one, or the first employee's.</summary>
    private async Task<int?> CompanyOfAsync(NotificationRecipients to, CancellationToken cancellationToken)
    {
        var companyId = to.CompanyId ?? _tenant.CompanyId;
        if (companyId == null && to.EmployeeIds.Count > 0)
        {
            companyId = (await _employees.GetByIdAsync(to.EmployeeIds.First(), cancellationToken))?.CompanyId;
        }

        return companyId;
    }
}
