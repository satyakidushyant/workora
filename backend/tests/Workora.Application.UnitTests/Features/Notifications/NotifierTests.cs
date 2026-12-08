using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Emails.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Xunit;

namespace Workora.Application.UnitTests.Features.Notifications;

public class NotifierTests
{
    private const string Permission = "leave.approve";
    private readonly Mock<INotificationRepository> _repo = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<Notification> _added = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICompanySettings> _settings = new();
    private readonly Mock<IEmailOutbox> _emails = new();
    private readonly Mock<IAppLinkBuilder> _links = new();
    private readonly List<EmailDraft> _drafts = new();
    private static readonly NotificationContent Content = new("Title", "Message", NotificationType.Info, "/app/leave");

    public NotifierTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero));
        _repo.Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((n, _) => _added.Add(n))
            .ReturnsAsync((Notification n, CancellationToken _) => n);
        _links.Setup(l => l.App(It.IsAny<string>())).Returns((string p) => "https://app.test" + p);
        _emails.Setup(e => e.QueueAsync(It.IsAny<EmailDraft>(), It.IsAny<CancellationToken>()))
            .Callback<EmailDraft, CancellationToken>((d, _) => _drafts.Add(d)).ReturnsAsync((OutboundEmail)null!);
        _repo.Setup(r => r.GetContactsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => ids.Select(id => new UserContact(id, $"u{id}@example.com", $"User {id}")).ToList());
    }

    private void EmailOn(int companyId) =>
        _settings.Setup(s => s.GetAsync(companyId, CompanySettingCatalog.EmailNotifications, It.IsAny<CancellationToken>())).ReturnsAsync(1m);

    private Notifier Notifier() => new(_repo.Object, _users.Object, _currentUser.Object, _clock.Object, NullLogger<Notifier>.Instance,
        _employees.Object, _tenant.Object, _settings.Object, _emails.Object, _links.Object);

    private void EmployeesHaveUsers(params int[] userIds) =>
        _repo.Setup(r => r.GetUserIdsOfEmployeesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(userIds);

    private void Holders(params int[] userIds) =>
        _repo.Setup(r => r.GetUserIdsWithPermissionAsync(Permission, 3, It.IsAny<CancellationToken>())).ReturnsAsync(userIds);

    private void SignedInAs(int userId)
    {
        var uuid = Guid.NewGuid();
        var user = User.Create(EmailAddress.Create("someone@example.com"), "Some", "One", "hash");
        user.Id = userId;
        _currentUser.Setup(c => c.UserId).Returns(uuid);
        _users.Setup(u => u.GetByUuidAsync(uuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
    }

    [Fact]
    public async Task Each_user_gets_one_notification_even_when_reached_twice()
    {
        EmployeesHaveUsers(10, 11);
        Holders(11, 12);

        await Notifier().NotifyAsync(NotificationRecipients.PermissionHolders(Permission, 3, 1, 2), Content, CancellationToken.None);

        _added.Select(n => n.UserId).Should().BeEquivalentTo(new[] { 10, 11, 12 });
        _added.Should().OnlyContain(n => n.Title == "Title" && n.CreatedAt == _clock.Object.UtcNow && !n.IsRead);
    }

    [Fact]
    public async Task The_person_acting_is_not_notified_of_their_own_action()
    {
        EmployeesHaveUsers(10, 20);
        SignedInAs(20);

        await Notifier().NotifyAsync(NotificationRecipients.Employees(1, 2), Content, CancellationToken.None);

        _added.Select(n => n.UserId).Should().Equal(10);
    }

    [Fact]
    public async Task Approvers_are_the_manager_when_the_manager_can_approve()
    {
        EmployeesHaveUsers(11);
        Holders(11, 12, 13);

        await Notifier().NotifyAsync(NotificationRecipients.Approvers(Permission, 3, managerEmployeeId: 5), Content, CancellationToken.None);

        _added.Select(n => n.UserId).Should().Equal(11);
    }

    [Fact]
    public async Task Approvers_are_everyone_who_can_approve_when_the_manager_cannot_or_there_is_none()
    {
        EmployeesHaveUsers(99);
        Holders(12, 13);

        await Notifier().NotifyAsync(NotificationRecipients.Approvers(Permission, 3, managerEmployeeId: 5), Content, CancellationToken.None);
        await Notifier().NotifyAsync(NotificationRecipients.Approvers(Permission, 3, managerEmployeeId: null), Content, CancellationToken.None);

        _added.Select(n => n.UserId).Should().Equal(12, 13, 12, 13);
    }

    [Fact]
    public async Task A_failure_finding_recipients_never_fails_the_caller()
    {
        _repo.Setup(r => r.GetUserIdsOfEmployeesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database down"));

        var act = () => Notifier().NotifyAsync(NotificationRecipients.Employees(1), Content, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task With_email_notifications_on_each_recipient_also_gets_an_email_with_a_full_link()
    {
        Holders(11, 12);
        EmailOn(3);

        await Notifier().NotifyAsync(NotificationRecipients.PermissionHolders(Permission, 3), Content, CancellationToken.None);

        _added.Should().HaveCount(2);
        _drafts.Select(d => d.To).Should().BeEquivalentTo("u11@example.com", "u12@example.com");
        _drafts.Should().OnlyContain(d => d.Kind == EmailKind.Notification && d.CompanyId == 3 && d.Values["link"] == "https://app.test/app/leave"
            && d.Values["title"] == "Title" && d.Values["message"] == "Message");
        _drafts.Single(d => d.To == "u11@example.com").Values["name"].Should().Be("User 11");
    }

    [Fact]
    public async Task With_email_notifications_off_no_email_is_queued()
    {
        Holders(11);

        await Notifier().NotifyAsync(NotificationRecipients.PermissionHolders(Permission, 3), Content, CancellationToken.None);

        _added.Should().ContainSingle();
        _drafts.Should().BeEmpty();
    }

    [Fact]
    public async Task Without_a_company_the_first_employee_s_company_is_used()
    {
        EmployeesHaveUsers(21);
        var employee = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        typeof(Employee).GetProperty("CompanyId")!.SetValue(employee, 7);
        _employees.Setup(e => e.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        EmailOn(7);

        await Notifier().NotifyAsync(NotificationRecipients.Employees(5), Content, CancellationToken.None);

        _drafts.Should().ContainSingle().Which.CompanyId.Should().Be(7);
    }

    [Fact]
    public async Task A_failing_email_keeps_the_in_app_notification()
    {
        Holders(11);
        EmailOn(3);
        _emails.Setup(e => e.QueueAsync(It.IsAny<EmailDraft>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        var act = () => Notifier().NotifyAsync(NotificationRecipients.PermissionHolders(Permission, 3), Content, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _added.Should().ContainSingle();
    }
}
