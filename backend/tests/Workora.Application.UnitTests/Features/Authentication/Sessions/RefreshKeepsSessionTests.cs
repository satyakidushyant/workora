using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.Handlers;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Authentication.Sessions;

/// <summary>A refresh (and so a company switch, which refreshes) stays in the same session (FR-03.6).</summary>
public class RefreshKeepsSessionTests
{
    [Fact]
    public async Task The_new_token_and_the_access_token_carry_the_same_session()
    {
        var user = User.Create(EmailAddress.Create("staff@workora.test"), "Sam", "Staff", "hash");
        user.Id = 8;
        var old = RefreshToken.Create(8, "hash:old", DateTimeOffset.UtcNow.AddDays(6), "192.0.2.1", "old-agent");

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetByIdAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var refreshTokens = new Mock<IRefreshTokenRepository>();
        refreshTokens.Setup(r => r.GetByTokenHashAsync("hash:old", It.IsAny<CancellationToken>())).ReturnsAsync(old);
        var tokens = new Mock<ITokenService>();
        tokens.Setup(t => t.HashToken(It.IsAny<string>())).Returns<string>(s => "hash:" + s);
        tokens.Setup(t => t.GenerateRefreshToken()).Returns("new");
        tokens.Setup(t => t.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), null, It.IsAny<Guid>()))
            .Returns("access");

        var handler = new RefreshTokenCommandHandler(users.Object, Mock.Of<IPermissionRepository>(), tokens.Object, refreshTokens.Object,
            Mock.Of<IUnitOfWork>(), Mock.Of<ITenantContextSetter>(), Mock.Of<ITenantSnapshotProvider>(),
            Mock.Of<IClientInfo>(c => c.IpAddress == "198.51.100.4" && c.UserAgent == "new-agent"));

        var result = await handler.Handle(new RefreshTokenCommand("old"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        old.IsRevoked.Should().BeTrue();
        refreshTokens.Verify(r => r.AddAsync(It.Is<RefreshToken>(t =>
            t.TokenHash == "hash:new" &&
            t.SessionUuid == old.SessionUuid &&
            t.SessionStartedAt == old.SessionStartedAt &&
            t.CreatedByIp == "198.51.100.4" &&
            !t.IsRevoked), It.IsAny<CancellationToken>()), Times.Once);
        tokens.Verify(t => t.GenerateAccessToken(user, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), null, old.SessionUuid), Times.Once);
    }
}
