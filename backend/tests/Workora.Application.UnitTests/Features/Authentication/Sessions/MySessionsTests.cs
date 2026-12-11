using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.Handlers;
using Workora.Application.Features.Authentication.Queries;
using Workora.Application.Features.Authentication.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Authentication.Sessions;

/// <summary>Own sessions and devices (FR-03.6): session identity across rotation, the list, and signing sessions out.</summary>
public class MySessionsTests
{
    private const string WindowsChrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private const string IPhoneSafari = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.5 Mobile/15E148 Safari/604.1";

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantContextSetter> _tenantContext = new();
    private readonly User _me;

    public MySessionsTests()
    {
        _me = User.Create(EmailAddress.Create("me@workora.test"), "Mia", "Self", "hash");
        _me.Id = 5;
        _currentUser.Setup(c => c.UserId).Returns(_me.Uuid);
        _users.Setup(u => u.GetByUuidAsync(_me.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(_me);
    }

    private MySessionHandlers Handlers() => new(_currentUser.Object, _users.Object, _refreshTokens.Object, _unitOfWork.Object,
        _tenantContext.Object, Mock.Of<IClientInfo>(c => c.IpAddress == "10.0.0.9" && c.UserAgent == "tests"), NullLogger<MySessionHandlers>.Instance);

    private static RefreshToken Token(int userId, string userAgent, DateTimeOffset issuedAt, string ip = "203.0.113.7")
    {
        var token = RefreshToken.Create(userId, Guid.NewGuid().ToString(), issuedAt.AddDays(7), ip, userAgent);
        token.CreatedAt = issuedAt;
        return token;
    }

    [Fact]
    public void Rotation_keeps_the_session_and_its_start_and_revokes_the_old_token()
    {
        var first = Token(5, WindowsChrome, Now.AddHours(-3));

        var second = first.Rotate("hash-2", Now.AddDays(7), "198.51.100.4", IPhoneSafari);

        first.IsRevoked.Should().BeTrue();
        second.IsRevoked.Should().BeFalse();
        second.SessionUuid.Should().Be(first.SessionUuid);
        second.SessionStartedAt.Should().Be(first.SessionStartedAt);
        second.UserId.Should().Be(5);
        second.CreatedByIp.Should().Be("198.51.100.4");
        second.Uuid.Should().NotBe(first.Uuid);
    }

    [Fact]
    public void A_new_sign_in_starts_a_new_session()
    {
        var a = Token(5, WindowsChrome, Now);
        var b = Token(5, WindowsChrome, Now);

        a.SessionUuid.Should().NotBe(b.SessionUuid);
        a.SessionUuid.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task The_list_has_one_row_per_session_newest_activity_first_and_marks_the_current_one()
    {
        var laptop = Token(5, WindowsChrome, Now.AddDays(-2));
        var phone = Token(5, IPhoneSafari, Now.AddHours(-1));
        // A session can briefly hold two active tokens; the newest one describes it.
        var laptopNewer = laptop.Rotate("hash-3", Now.AddDays(7), "192.0.2.1", WindowsChrome);
        laptopNewer.CreatedAt = Now.AddMinutes(-5);
        var laptopOlderStillActive = Token(5, WindowsChrome, Now.AddDays(-2));
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.SessionUuid))!.SetValue(laptopOlderStillActive, laptop.SessionUuid);

        _refreshTokens.Setup(r => r.GetActiveSessionsByUserIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { phone, laptopOlderStillActive, laptopNewer });
        _currentUser.Setup(c => c.SessionId).Returns(phone.SessionUuid);

        var result = await Handlers().Handle(new ListMySessionsQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().HaveCount(2);
        var first = result.Data![0];
        first.Id.Should().Be(laptop.SessionUuid);
        first.CreatedByIp.Should().Be("192.0.2.1");
        first.Device.Should().Be("Chrome on Windows");
        first.SignedInAt.Should().Be(laptop.SessionStartedAt);
        first.LastActiveAt.Should().Be(Now.AddMinutes(-5));
        first.IsCurrent.Should().BeFalse();
        var second = result.Data[1];
        second.Id.Should().Be(phone.SessionUuid);
        second.Device.Should().Be("Safari on iPhone");
        second.IsCurrent.Should().BeTrue();
        _tenantContext.Verify(t => t.SetSystem(), Times.Once);
    }

    [Fact]
    public async Task Signing_out_an_own_session_revokes_all_its_active_tokens()
    {
        var a = Token(5, WindowsChrome, Now.AddHours(-2));
        var b = a.Rotate("hash-b", Now.AddDays(7), "192.0.2.1", WindowsChrome);
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.IsRevoked))!.SetValue(a, false);
        _refreshTokens.Setup(r => r.GetActiveBySessionAsync(5, a.SessionUuid, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { a, b });
        _currentUser.Setup(c => c.SessionId).Returns(Guid.NewGuid());

        var result = await Handlers().Handle(new RevokeMySessionCommand(a.SessionUuid), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be(AuthMessages.SessionSignedOut);
        result.Data!.Sessions.Should().Be(1);
        result.Data.CurrentSessionSignedOut.Should().BeFalse();
        a.IsRevoked.Should().BeTrue();
        b.IsRevoked.Should().BeTrue();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Another_users_session_is_not_found_and_nothing_is_saved()
    {
        var someoneElses = Token(99, WindowsChrome, Now);
        // The repository reads by the caller's id and the session together, so another user's session gives no rows.
        _refreshTokens.Setup(r => r.GetActiveBySessionAsync(5, someoneElses.SessionUuid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RefreshToken>());

        var act = () => Handlers().Handle(new RevokeMySessionCommand(someoneElses.SessionUuid), CancellationToken.None);

        (await act.Should().ThrowAsync<NotFoundException>()).WithMessage(AuthMessages.SessionNotFound);
        someoneElses.IsRevoked.Should().BeFalse();
        _refreshTokens.Verify(r => r.GetActiveBySessionAsync(99, It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Signing_out_the_current_session_is_allowed_and_says_so()
    {
        var mine = Token(5, WindowsChrome, Now);
        _refreshTokens.Setup(r => r.GetActiveBySessionAsync(5, mine.SessionUuid, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { mine });
        _currentUser.Setup(c => c.SessionId).Returns(mine.SessionUuid);

        var result = await Handlers().Handle(new RevokeMySessionCommand(mine.SessionUuid), CancellationToken.None);

        result.Data!.CurrentSessionSignedOut.Should().BeTrue();
        mine.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Signing_out_other_devices_keeps_the_current_session()
    {
        var current = Token(5, WindowsChrome, Now);
        var phone = Token(5, IPhoneSafari, Now.AddDays(-1));
        var tablet = Token(5, IPhoneSafari, Now.AddDays(-3));
        _refreshTokens.Setup(r => r.GetActiveTrackedByUserIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { current, phone, tablet });
        _currentUser.Setup(c => c.SessionId).Returns(current.SessionUuid);

        var result = await Handlers().Handle(new RevokeOtherSessionsCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Sessions.Should().Be(2);
        result.Data.CurrentSessionSignedOut.Should().BeFalse();
        current.IsRevoked.Should().BeFalse();
        phone.IsRevoked.Should().BeTrue();
        tablet.IsRevoked.Should().BeTrue();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Signing_out_other_devices_with_an_old_token_without_a_session_signs_out_everything()
    {
        var a = Token(5, WindowsChrome, Now);
        var b = Token(5, IPhoneSafari, Now.AddDays(-1));
        _refreshTokens.Setup(r => r.GetActiveTrackedByUserIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { a, b });
        _currentUser.Setup(c => c.SessionId).Returns((Guid?)null);

        var result = await Handlers().Handle(new RevokeOtherSessionsCommand(), CancellationToken.None);

        result.Data!.Sessions.Should().Be(2);
        result.Data.CurrentSessionSignedOut.Should().BeTrue();
        a.IsRevoked.Should().BeTrue();
        b.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Signing_out_other_devices_when_there_are_none_saves_nothing()
    {
        var current = Token(5, WindowsChrome, Now);
        _refreshTokens.Setup(r => r.GetActiveTrackedByUserIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { current });
        _currentUser.Setup(c => c.SessionId).Returns(current.SessionUuid);

        var result = await Handlers().Handle(new RevokeOtherSessionsCommand(), CancellationToken.None);

        result.Data!.Sessions.Should().Be(0);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Without_a_signed_in_user_nothing_is_read()
    {
        _currentUser.Setup(c => c.UserId).Returns((Guid?)null);

        var act = () => Handlers().Handle(new RevokeOtherSessionsCommand(), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
        _refreshTokens.VerifyNoOtherCalls();
    }

    [Fact]
    public void The_session_id_is_required()
    {
        var result = new RevokeMySessionCommandValidator().Validate(new RevokeMySessionCommand(Guid.Empty));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(RevokeMySessionCommand.SessionId) && e.ErrorMessage == AuthMessages.ChooseSession);
    }
}
