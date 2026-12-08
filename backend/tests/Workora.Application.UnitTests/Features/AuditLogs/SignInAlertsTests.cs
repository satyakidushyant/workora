using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Xunit;

namespace Workora.Application.UnitTests.Features.AuditLogs;

public class SignInAlertsTests
{
    private readonly Mock<ISignInAlertReader> _reader = new();
    private readonly Mock<INotificationRepository> _notifications = new();
    private readonly Mock<IEmailOutbox> _emails = new();
    private readonly Mock<ICompanySettings> _settings = new();
    private readonly List<Notification> _added = new();
    private readonly List<EmailDraft> _queued = new();
    private readonly SignInAlerts _alerts;

    public SignInAlertsTests()
    {
        _notifications.Setup(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((n, _) => _added.Add(n));
        _notifications.Setup(n => n.GetContactsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => ids.Select(i => new UserContact(i, $"admin{i}@acme.test", $"Admin {i}")).ToList());
        _emails.Setup(e => e.QueueAsync(It.IsAny<EmailDraft>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmailDraft d, CancellationToken _) =>
            {
                _queued.Add(d);
                return OutboundEmail.Queue(d.CompanyId, d.Kind, d.To, d.ToName, "Acme", null, "s", "h", "t", DateTimeOffset.UnixEpoch);
            });
        var links = Mock.Of<IAppLinkBuilder>(l => l.App(It.IsAny<string>()) == "https://app.test/x");
        var clock = Mock.Of<IDateTimeProvider>(c => c.UtcNow == DateTimeOffset.UnixEpoch);
        _alerts = new SignInAlerts(_reader.Object, _notifications.Object, _emails.Object, _settings.Object, links, clock, NullLogger<SignInAlerts>.Instance);
    }

    private static User Locked(int? tenantId = 7)
    {
        var user = User.Create(EmailAddress.Create("asha@acme.test"), "Asha", "Rao", "hash");
        user.AssignTenant(tenantId);
        for (var i = 0; i < SignInLimits.MaxFailedAttempts; i++) user.RecordFailedLogin();
        return user;
    }

    private void Watchers(int? companyId, params int[] ids) =>
        _reader.Setup(r => r.TargetAsync(7, It.IsAny<int>(), It.IsAny<int?>(), PolicyNames.Audit.View, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SignInAlertTarget(companyId, ids));

    private void EmailNotifications(bool on) =>
        _settings.Setup(s => s.GetAsync(It.IsAny<int>(), CompanySettingCatalog.EmailNotifications, It.IsAny<CancellationToken>())).ReturnsAsync(on ? 1m : 0m);

    [Fact]
    public void The_fifth_wrong_password_locks_the_account()
    {
        var user = User.Create(EmailAddress.Create("a@b.test"), "A", "B", "hash");
        for (var i = 1; i < SignInLimits.MaxFailedAttempts; i++) user.RecordFailedLogin();
        user.IsLockedOut.Should().BeFalse();
        user.RecordFailedLogin();
        user.IsLockedOut.Should().BeTrue();
        user.LockoutEnd.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(SignInLimits.LockoutMinutes), TimeSpan.FromMinutes(1));
        user.ResetFailedLogin();
        user.IsLockedOut.Should().BeFalse();
        user.FailedLoginAttempts.Should().Be(0);
    }

    [Fact]
    public async Task Audit_readers_are_notified_in_the_organization_with_the_address_and_browser()
    {
        Watchers(3, 11, 12);
        EmailNotifications(false);

        await _alerts.AccountLockedAsync(Locked(), "203.0.113.7", "Mozilla/5.0  (Windows)", CancellationToken.None);

        _added.Should().HaveCount(2);
        _added.Select(n => n.UserId).Should().BeEquivalentTo(new[] { 11, 12 });
        _added.Should().OnlyContain(n => n.TenantId == 7 && n.Type == NotificationType.Alert && n.ActionUrl == NotificationLimits.AuditSignInsUrl);
        _added[0].Message.Should().Contain("Asha Rao").And.Contain("asha@acme.test").And.Contain("203.0.113.7").And.Contain("Mozilla/5.0 (Windows)")
            .And.Contain($"{SignInLimits.MaxFailedAttempts} wrong passwords");
    }

    [Fact]
    public async Task The_person_always_gets_a_security_email_and_admins_one_only_when_email_notifications_are_on()
    {
        Watchers(3, 11);
        EmailNotifications(false);
        await _alerts.AccountLockedAsync(Locked(), "203.0.113.7", "x", CancellationToken.None);
        _queued.Should().ContainSingle(d => d.Kind == EmailKind.AccountLocked && d.To == "asha@acme.test");
        _queued.Should().NotContain(d => d.Kind == EmailKind.Notification);

        _queued.Clear();
        EmailNotifications(true);
        await _alerts.AccountLockedAsync(Locked(), "203.0.113.7", "x", CancellationToken.None);
        _queued.Should().Contain(d => d.Kind == EmailKind.Notification && d.To == "admin11@acme.test" && d.CompanyId == 3);
        _queued.Should().ContainSingle(d => d.Kind == EmailKind.AccountLocked);
        var own = _queued.Single(d => d.Kind == EmailKind.AccountLocked);
        own.Values["attempts"].Should().Be("5");
        own.Values["ip"].Should().Be("203.0.113.7");
    }

    [Fact]
    public async Task Nothing_is_sent_for_an_account_that_is_not_locked_or_has_no_organization()
    {
        Watchers(3, 11);
        var open = User.Create(EmailAddress.Create("a@b.test"), "A", "B", "hash");
        open.AssignTenant(7);
        await _alerts.AccountLockedAsync(open, "1.1.1.1", "x", CancellationToken.None);
        await _alerts.AccountLockedAsync(Locked(tenantId: null), "1.1.1.1", "x", CancellationToken.None);

        _added.Should().BeEmpty();
        _queued.Should().BeEmpty();
    }

    [Fact]
    public async Task A_failure_while_alerting_never_fails_the_sign_in()
    {
        _reader.Setup(r => r.TargetAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        var act = () => _alerts.AccountLockedAsync(Locked(), "1.1.1.1", "x", CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData(null, "an unknown browser")]
    [InlineData("  ", "an unknown browser")]
    [InlineData("Mozilla/5.0\n(X11;   Linux)", "Mozilla/5.0 (X11; Linux)")]
    public void Browsers_are_written_on_one_line(string? agent, string expected) => SignInAlerts.Browser(agent).Should().Be(expected);

    [Fact]
    public void Long_browsers_are_cut()
    {
        var text = SignInAlerts.Browser(new string('a', 500));
        text.Should().HaveLength(SignInLimits.BrowserMaxLength + 1).And.EndWith("…");
    }

    [Fact]
    public void The_lock_end_is_written_in_utc() =>
        SignInAlerts.Until(new DateTimeOffset(2027, 1, 12, 16, 15, 0, TimeSpan.FromHours(5.5))).Should().Be("12 Jan 2027, 10:45 UTC");

    [Fact]
    public void The_account_locked_email_has_workoras_own_wording_with_every_value()
    {
        var definition = EmailTemplateCatalog.Get(EmailKind.AccountLocked);
        definition.Editable.Should().BeFalse();
        foreach (var key in new[] { "name", "attempts", "until", "ip", "browser", "link" })
        {
            definition.Body.Should().Contain("{{" + key + "}}");
        }
    }
}
