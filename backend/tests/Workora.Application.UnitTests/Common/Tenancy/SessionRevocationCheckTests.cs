using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Shared.Constants.Errors;

namespace Workora.Application.UnitTests.Common.Tenancy;

/// <summary>An access token stops working as soon as its session is signed out (FR-03.6).</summary>
public class SessionRevocationCheckTests
{
    private readonly Mock<ISessionStateProvider> _sessions = new();

    [Fact]
    public async Task A_token_of_a_signed_in_session_passes()
    {
        var sid = Guid.NewGuid();
        _sessions.Setup(s => s.IsActiveAsync(sid, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => SessionRevocationCheck.EnsureActiveAsync(sid.ToString(), _sessions.Object, CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task A_token_of_a_revoked_session_is_refused_with_401()
    {
        var sid = Guid.NewGuid();
        _sessions.Setup(s => s.IsActiveAsync(sid, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => SessionRevocationCheck.EnsureActiveAsync(sid.ToString(), _sessions.Object, CancellationToken.None);

        var thrown = await act.Should().ThrowAsync<TenantAccessException>();
        thrown.Which.StatusCode.Should().Be(401);
        thrown.Which.ErrorCode.Should().Be(TenancyErrorCodes.SessionRevoked);
    }

    [Fact]
    public async Task A_token_issued_before_sessions_had_an_id_keeps_working()
    {
        var act = () => SessionRevocationCheck.EnsureActiveAsync(null, _sessions.Object, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _sessions.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_malformed_session_id_is_refused()
    {
        var act = () => SessionRevocationCheck.EnsureActiveAsync("not-a-guid", _sessions.Object, CancellationToken.None);

        await act.Should().ThrowAsync<TenantAccessException>();
    }
}
