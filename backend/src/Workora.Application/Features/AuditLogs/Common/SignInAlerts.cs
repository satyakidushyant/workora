using System.Globalization;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Features.AuditLogs.Common;

/// <summary>Tells people when an account is locked after wrong passwords; the caller saves.</summary>
public interface ISignInAlerts
{
    /// <summary>
    /// The account has just been locked: whoever may read the audit log in the organization gets a notification (and an email when the
    /// company's email notifications are on), and the person gets a security email. Never fails the caller.
    /// </summary>
    Task AccountLockedAsync(User user, string? ipAddress, string? userAgent, CancellationToken cancellationToken);
}

/// <summary>Default <see cref="ISignInAlerts"/>.</summary>
public sealed class SignInAlerts : ISignInAlerts
{
    private readonly ISignInAlertReader _reader;
    private readonly INotificationRepository _notifications;
    private readonly IEmailOutbox _emails;
    private readonly ICompanySettings _settings;
    private readonly IAppLinkBuilder _links;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<SignInAlerts> _logger;

    /// <summary>Initializes a new instance of the <see cref="SignInAlerts"/> class.</summary>
    public SignInAlerts(ISignInAlertReader reader, INotificationRepository notifications, IEmailOutbox emails, ICompanySettings settings,
        IAppLinkBuilder links, IDateTimeProvider clock, ILogger<SignInAlerts> logger)
    {
        _reader = reader;
        _notifications = notifications;
        _emails = emails;
        _settings = settings;
        _links = links;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task AccountLockedAsync(User user, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        if (user.TenantId is not int tenantId || user.LockoutEnd is not { } until) return;
        try
        {
            var target = await _reader.TargetAsync(tenantId, user.Id, user.EmployeeId, PolicyNames.Audit.View, cancellationToken);
            var name = $"{user.FirstName} {user.LastName}".Trim();
            var email = user.Email.Value;
            var ip = string.IsNullOrWhiteSpace(ipAddress) ? "an unknown address" : ipAddress.Trim();
            var browser = Browser(userAgent);
            var when = Until(until);

            var content = NotificationTexts.AccountLocked(name, email, when, user.FailedLoginAttempts, ip, browser);
            var now = _clock.UtcNow;
            foreach (var watcher in target.WatcherUserIds)
            {
                var notification = Notification.Create(watcher, content.Title, content.Message, content.Type, content.ActionUrl, now);
                notification.AssignTenant(tenantId);
                await _notifications.AddAsync(notification, cancellationToken);
            }

            if (target.CompanyId is int companyId && target.WatcherUserIds.Count > 0
                && await _settings.GetAsync(companyId, CompanySettingCatalog.EmailNotifications, cancellationToken) == 1m)
            {
                var link = _links.App(content.ActionUrl ?? "/app");
                foreach (var contact in await _notifications.GetContactsAsync(target.WatcherUserIds, cancellationToken))
                {
                    var queued = await _emails.QueueAsync(new EmailDraft(EmailKind.Notification, contact.Email, contact.Name, companyId,
                        new Dictionary<string, string>
                        {
                            ["name"] = contact.Name,
                            ["title"] = content.Title,
                            ["message"] = content.Message,
                            ["link"] = link,
                        }), cancellationToken);
                    queued.AssignTenant(tenantId);
                }
            }

            var own = await _emails.QueueAsync(new EmailDraft(EmailKind.AccountLocked, email, name, null, new Dictionary<string, string>
            {
                ["name"] = string.IsNullOrWhiteSpace(name) ? email : name,
                ["attempts"] = user.FailedLoginAttempts.ToString(CultureInfo.InvariantCulture),
                ["until"] = when,
                ["ip"] = ip,
                ["browser"] = browser,
                ["link"] = _links.App(SignInLimits.ForgotPasswordPath),
            }), cancellationToken);
            own.AssignTenant(tenantId);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning(e, AuditLogLogMessages.LockAlertSkipped, user.Id);
        }
    }

    /// <summary>The lock's end as alerts write it.</summary>
    public static string Until(DateTimeOffset until) => until.ToUniversalTime().ToString(SignInLimits.UntilFormat, CultureInfo.InvariantCulture);

    /// <summary>The browser as sent, on one line and cut to a readable length; "an unknown browser" when none was sent.</summary>
    public static string Browser(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return "an unknown browser";
        var text = string.Join(' ', userAgent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length > SignInLimits.BrowserMaxLength ? text[..SignInLimits.BrowserMaxLength].TrimEnd() + "…" : text;
    }
}
