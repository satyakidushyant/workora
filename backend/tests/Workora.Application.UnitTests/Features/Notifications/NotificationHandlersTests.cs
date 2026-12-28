using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Commands;
using Workora.Application.Features.Notifications.Handlers;
using Workora.Application.Features.Notifications.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Notifications;

public class NotificationHandlersTests
{
    private const int Me = 7;
    private readonly Mock<INotificationRepository> _repo = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly DateTimeOffset _now = new(2026, 12, 4, 6, 0, 0, TimeSpan.Zero);

    public NotificationHandlersTests()
    {
        var uuid = Guid.NewGuid();
        var user = User.Create(EmailAddress.Create("me@example.com"), "Me", "Myself", "hash");
        user.Id = Me;
        _currentUser.Setup(c => c.UserId).Returns(uuid);
        _users.Setup(u => u.GetByUuidAsync(uuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _clock.Setup(c => c.UtcNow).Returns(_now);
    }

    private NotificationHandlers Handler() => new(_repo.Object, _users.Object, _currentUser.Object, _clock.Object, _unitOfWork.Object);

    [Fact]
    public async Task The_list_is_the_callers_own_with_the_unread_count()
    {
        var n = Notification.Create(Me, "Leave approved", "Your leave was approved.", NotificationType.Success, "/app/leave/my", _now);
        _repo.Setup(r => r.GetUserNotificationsPagedAsync(Me, 1, 20, false, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { n });
        _repo.Setup(r => r.GetUserNotificationsCountAsync(Me, false, It.IsAny<CancellationToken>())).ReturnsAsync(5);
        _repo.Setup(r => r.GetUserNotificationsCountAsync(Me, true, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var page = (await Handler().Handle(new GetNotificationsQuery(), CancellationToken.None)).Data!;

        page.Items.Should().ContainSingle().Which.Title.Should().Be("Leave approved");
        page.TotalCount.Should().Be(5);
        page.UnreadCount.Should().Be(2);
    }

    [Fact]
    public async Task Someone_elses_notification_reads_as_not_found()
    {
        _repo.Setup(r => r.GetForUserAsync(FakeEntityIdResolver.Uuid(3), Me, It.IsAny<CancellationToken>())).ReturnsAsync((Notification?)null);

        var result = await Handler().Handle(new MarkNotificationReadCommand(FakeEntityIdResolver.Uuid(3)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(NotificationMessages.NotFound);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Marking_read_stamps_the_clock_time_and_saves()
    {
        var n = Notification.Create(Me, "Title", "Message", NotificationType.Info, null, _now.AddHours(-1));
        _repo.Setup(r => r.GetForUserAsync(FakeEntityIdResolver.Uuid(3), Me, It.IsAny<CancellationToken>())).ReturnsAsync(n);

        var result = await Handler().Handle(new MarkNotificationReadCommand(FakeEntityIdResolver.Uuid(3)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        n.ReadAt.Should().Be(_now);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Without_a_user_nothing_is_read()
    {
        _currentUser.Setup(c => c.UserId).Returns((Guid?)null);

        var result = await Handler().Handle(new GetUnreadNotificationCountQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _repo.VerifyNoOtherCalls();
    }
}
