using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Users;

/// <summary>An owner or Workora support emails a user a link to choose a new password (FR-AC.5 fix-it actions).</summary>
public class SendPasswordLinkTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 5, 9, 0, 0, TimeSpan.Zero);
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordResetTokenRepository> _resetTokens = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IAppLinkBuilder> _links = new();
    private readonly Mock<IDateTimeProvider> _clock = new();

    public SendPasswordLinkTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tokens.Setup(t => t.HashToken(It.IsAny<string>())).Returns("hashed");
        _links.Setup(l => l.ResetPassword(It.IsAny<string>(), "ravi@globex.test")).Returns("http://portal/reset-password?token=x");
    }

    private SendPasswordLinkCommandHandler Handler() => new(_users.Object, _resetTokens.Object, _tokens.Object, _unitOfWork.Object, _links.Object, _clock.Object);

    private User Member(bool active = true, int? tenantId = 7)
    {
        var user = User.Create(EmailAddress.Create("ravi@globex.test"), "Ravi", "Shah", "hash");
        user.Id = 40;
        user.AssignTenant(tenantId);
        user.IsActive = active;
        _users.Setup(u => u.GetByUuidAsync(FakeEntityIdResolver.Uuid(40), It.IsAny<CancellationToken>())).ReturnsAsync(user);
        return user;
    }

    [Fact]
    public async Task Handle_StoresAHashedTokenForADayInTheUsersOrganization()
    {
        Member();
        PasswordResetToken? saved = null;
        _resetTokens.Setup(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Callback<PasswordResetToken, CancellationToken>((t, _) => saved = t);

        var result = await Handler().Handle(new SendPasswordLinkCommand(FakeEntityIdResolver.Uuid(40)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        saved!.TokenHash.Should().Be("hashed");
        saved.ExpiresAt.Should().Be(Now.AddHours(24));
        saved.TenantId.Should().Be(7);
        saved.UserId.Should().Be(40);
        saved.DomainEvents.Should().ContainSingle();
        _links.Verify(l => l.ResetPassword(It.IsAny<string>(), "ravi@globex.test"));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Handle_ForADeactivatedUser_IsRefused()
    {
        Member(active: false);

        var result = await Handler().Handle(new SendPasswordLinkCommand(FakeEntityIdResolver.Uuid(40)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _resetTokens.Verify(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ForAStaffAccountOrUnknownUser_IsNotFound()
    {
        Member(tenantId: null);
        var staff = () => Handler().Handle(new SendPasswordLinkCommand(FakeEntityIdResolver.Uuid(40)), CancellationToken.None);
        var unknown = () => Handler().Handle(new SendPasswordLinkCommand(FakeEntityIdResolver.Uuid(41)), CancellationToken.None);

        await staff.Should().ThrowAsync<NotFoundException>();
        await unknown.Should().ThrowAsync<NotFoundException>();
    }
}
