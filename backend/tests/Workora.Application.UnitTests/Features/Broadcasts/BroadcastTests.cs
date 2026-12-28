using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Broadcasts.Commands;
using Workora.Application.Features.Broadcasts.Common;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Application.Features.Broadcasts.Handlers;
using Workora.Application.Features.Emails.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Broadcasts;

public class BroadcastTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 6, 0, 0, TimeSpan.Zero);
    private static readonly Guid Acme = Guid.NewGuid();
    private static readonly Guid Globex = Guid.NewGuid();

    private readonly Mock<IPlatformBroadcastRepository> _broadcasts = new();
    private readonly Mock<INotificationRepository> _notifications = new();
    private readonly Mock<IEmailOutbox> _emails = new();
    private readonly Mock<IAppLinkBuilder> _links = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly List<Notification> _added = new();
    private readonly List<EmailDraft> _drafts = new();
    private readonly List<PlatformBroadcast> _saved = new();

    public BroadcastTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _links.Setup(l => l.App(It.IsAny<string>())).Returns<string>(p => "https://app.test" + p);
        _broadcasts.Setup(b => b.GetTenantsAsync(It.IsAny<IReadOnlyCollection<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid>? uuids, CancellationToken _) => new[]
                {
                    new BroadcastTenant(1, Acme, "Acme", "ACME", TenantStatus.Active),
                    new BroadcastTenant(2, Globex, "Globex", "GLOBEX", TenantStatus.Suspended),
                }.Where(t => uuids == null || uuids.Contains(t.Uuid)).ToList());
        _broadcasts.Setup(b => b.GetTenantAdminsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => new[]
                {
                    new BroadcastRecipient(1, 10, "wanda@acme.test", "Wanda Owner"),
                    new BroadcastRecipient(1, 11, null, "No Mail"),
                    new BroadcastRecipient(2, 20, "gail@globex.test", "Gail Admin"),
                }.Where(r => ids.Contains(r.TenantId)).ToList());
        _broadcasts.Setup(b => b.AddAsync(It.IsAny<PlatformBroadcast>(), It.IsAny<CancellationToken>()))
            .Callback<PlatformBroadcast, CancellationToken>((b, _) => _saved.Add(b)).ReturnsAsync((PlatformBroadcast b, CancellationToken _) => b);
        _notifications.Setup(n => n.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((n, _) => _added.Add(n)).ReturnsAsync((Notification n, CancellationToken _) => n);
        _emails.Setup(e => e.QueueAsync(It.IsAny<EmailDraft>(), It.IsAny<CancellationToken>()))
            .Callback<EmailDraft, CancellationToken>((d, _) => _drafts.Add(d)).ReturnsAsync((OutboundEmail)null!);
    }

    private BroadcastHandlers Handlers() => new(_broadcasts.Object, _notifications.Object, _emails.Object, _links.Object, _users.Object,
        _currentUser.Object, _tenant.Object, _unitOfWork.Object, _clock.Object);

    private static SendBroadcastCommand Command(bool all = true, Guid[]? uuids = null, bool email = true,
        BroadcastKind kind = BroadcastKind.Maintenance) =>
        new("Offline on Sunday", "From 2:00 to 3:00 India time.", kind, all, uuids, email);

    [Fact]
    public async Task Send_to_all_notifies_every_admin_in_their_own_organization()
    {
        var result = await Handlers().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be("Sent to 3 admins in 2 organizations.");
        _added.Select(n => (n.UserId, n.TenantId)).Should().BeEquivalentTo(new[] { (10, (int?)1), (11, (int?)1), (20, (int?)2) });
        _added.Should().OnlyContain(n => n.Title == "Maintenance: Offline on Sunday" && n.Type == NotificationType.Warning && n.ActionUrl == null);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Send_emails_only_admins_with_an_address_from_Workora()
    {
        await Handlers().Handle(Command(), CancellationToken.None);

        _drafts.Select(d => d.To).Should().BeEquivalentTo("wanda@acme.test", "gail@globex.test");
        _drafts.Should().OnlyContain(d => d.Kind == EmailKind.PlatformBroadcast && d.CompanyId == null && d.Values["link"] == "https://app.test/app");
        _saved.Single().EmailCount.Should().Be(2);
        _saved.Single().RecipientCount.Should().Be(3);
    }

    [Fact]
    public async Task Send_without_email_queues_none()
    {
        await Handlers().Handle(Command(email: false), CancellationToken.None);

        _drafts.Should().BeEmpty();
        _added.Should().HaveCount(3);
        _saved.Single().EmailCount.Should().Be(0);
    }

    [Fact]
    public async Task Send_to_chosen_organizations_reaches_only_their_admins()
    {
        var result = await Handlers().Handle(Command(false, new[] { Globex }), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _added.Select(n => n.UserId).Should().Equal(20);
        _saved.Single().TenantIds.Should().Equal(2);
        _saved.Single().AllOrganizations.Should().BeFalse();
        result.Data!.Organizations.Should().Equal(new BroadcastOrganizationDto(Globex, "Globex"));
    }

    [Fact]
    public async Task An_unknown_organization_is_refused()
    {
        var result = await Handlers().Handle(Command(false, new[] { Acme, Guid.NewGuid() }), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(BroadcastMessages.UnknownOrganizations);
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task Support_mode_cannot_send()
    {
        _tenant.Setup(t => t.IsSupportMode).Returns(true);

        var result = await Handlers().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(BroadcastMessages.LeaveSupportMode);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Organizations_without_admins_are_refused()
    {
        _broadcasts.Setup(b => b.GetTenantAdminsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BroadcastRecipient>());

        var result = await Handlers().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(BroadcastMessages.NoAdmins);
    }

    [Fact]
    public void Kinds_set_the_notification_look_and_title()
    {
        BroadcastRules.NotificationTypeOf(BroadcastKind.Info).Should().Be(NotificationType.Info);
        BroadcastRules.NotificationTypeOf(BroadcastKind.Important).Should().Be(NotificationType.Alert);
        BroadcastRules.NotificationTitle(BroadcastKind.Info, " New reports ").Should().Be("New reports");
        BroadcastRules.NotificationTitle(BroadcastKind.Important, "Renew by Friday").Should().Be("Important: Renew by Friday");
    }

    [Fact]
    public void A_removed_organization_shows_no_number()
    {
        var sent = PlatformBroadcast.Send("t", "m", BroadcastKind.Info, false, new[] { 1, 9 }, false, 2, 0, null, "", Now);

        var dto = BroadcastDto.From(sent, new Dictionary<int, BroadcastOrganizationDto> { [1] = new(Acme, "Acme") });

        dto.Id.Should().Be(sent.Uuid);
        dto.Organizations.Should().Equal(new BroadcastOrganizationDto(Acme, "Acme"),
            new BroadcastOrganizationDto(null, BroadcastMessages.RemovedOrganization));
    }

    [Fact]
    public void Chosen_is_null_for_all_and_each_organization_once_otherwise()
    {
        BroadcastRules.Chosen(true, new[] { Acme }).Should().BeNull();
        BroadcastRules.Chosen(false, new[] { Acme, Acme, Guid.Empty, Globex }).Should().Equal(Acme, Globex);
        BroadcastRules.Chosen(false, null).Should().BeEmpty();
    }

    [Fact]
    public void A_broadcast_needs_a_title_a_message_and_someone_to_reach()
    {
        var act = () => PlatformBroadcast.Send(" ", "m", BroadcastKind.Info, true, new[] { 1 }, true, 1, 1, null, "", Now);
        act.Should().Throw<DomainException>().WithMessage(BroadcastMessages.TitleRequired);
        act = () => PlatformBroadcast.Send("t", new string('x', 1001), BroadcastKind.Info, true, new[] { 1 }, true, 1, 1, null, "", Now);
        act.Should().Throw<DomainException>().WithMessage(BroadcastMessages.MessageTooLong);
        act = () => PlatformBroadcast.Send("t", "m", BroadcastKind.Info, true, Array.Empty<int>(), true, 0, 0, null, "", Now);
        act.Should().Throw<DomainException>().WithMessage(BroadcastMessages.NoAdmins);

        var b = PlatformBroadcast.Send(" t ", " m ", BroadcastKind.Info, false, new[] { 2, 1, 2 }, false, 3, 3, 5, " Sam ", Now);
        b.TenantIds.Should().Equal(1, 2);
        b.EmailCount.Should().Be(0);
        b.Title.Should().Be("t");
        b.SentByName.Should().Be("Sam");
    }
}
