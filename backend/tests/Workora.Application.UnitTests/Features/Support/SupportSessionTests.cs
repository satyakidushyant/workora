using System.Reflection;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Support.Commands;
using Workora.Application.Features.Support.Handlers;
using Workora.Application.Features.Support.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Xunit;

namespace Workora.Application.UnitTests.Features.Support;

/// <summary>Support sessions in the portal: the one-time hand-over code from the admin app (FR-AC.5, FR-AC.5a).</summary>
public class SupportSessionTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid TenantUuid = Guid.NewGuid();
    private static readonly Guid FirstCompany = Guid.NewGuid();

    private readonly Mock<ISupportHandoffStore> _handoffs = new();
    private readonly Mock<ITenantSnapshotProvider> _tenants = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPermissionRepository> _permissions = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IClientInfo> _client = new();
    private readonly Mock<ITenantContextSetter> _tenantContext = new();
    private readonly User _staff = Staff(TenancyPermissions.Support);

    public SupportSessionTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _tokens.Setup(t => t.GenerateRefreshToken()).Returns("raw-code");
        _tokens.Setup(t => t.HashToken(It.IsAny<string>())).Returns<string>(s => "hash:" + s);
        _tokens.Setup(t => t.GenerateAccessToken(It.IsAny<User>(), It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), null, It.IsAny<Guid>())).Returns("access");
        _tenants.Setup(t => t.GetByUuidAsync(TenantUuid, It.IsAny<CancellationToken>())).ReturnsAsync(new TenantInfo(7, TenantUuid, "GLOBEX", "Globex", TenantStatus.Trial, new[]
        {
            new TenantCompanyInfo(12, Guid.NewGuid(), "C2", "Second", true),
            new TenantCompanyInfo(9, Guid.NewGuid(), "C0", "Closed", false),
            new TenantCompanyInfo(10, FirstCompany, "C1", "First", true),
        }));
        _currentUser.Setup(c => c.UserId).Returns(_staff.Uuid);
        _users.Setup(u => u.GetByUuidAsync(_staff.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(_staff);
    }

    private SupportSessionHandlers Handlers() => new(_handoffs.Object, _tenants.Object, _currentUser.Object, _users.Object, _permissions.Object,
        _refreshTokens.Object, _tokens.Object, _unitOfWork.Object, _clock.Object, _client.Object, _tenantContext.Object);

    /// <summary>A Workora staff account whose one role holds <paramref name="permissions"/>.</summary>
    private static User Staff(params string[] permissions)
    {
        var user = User.Create(EmailAddress.Create("support@workora.test"), "Sam", "Port", "hash");
        user.Id = 3;
        var role = Role.Create(RoleNames.PlatformSupport, isPlatformRole: true);
        var rolePermissions = (List<RolePermission>)typeof(Role).GetField("_rolePermissions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(role)!;
        foreach (var code in permissions)
        {
            var rp = RolePermission.Create(0, 0);
            typeof(RolePermission).GetProperty(nameof(RolePermission.Permission))!.SetValue(rp, Permission.Create(code, code, "Platform"));
            rolePermissions.Add(rp);
        }

        var userRole = UserRole.Create(user.Id, 0);
        typeof(UserRole).GetProperty(nameof(UserRole.Role))!.SetValue(userRole, role);
        ((List<UserRole>)typeof(User).GetField("_userRoles", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(user)!).Add(userRole);
        return user;
    }

    private void Redeems(bool allowChanges, User? user = null)
    {
        var handoff = SupportHandoff.Create(3, TenantUuid, "hash:code", "  Ticket 42: payroll  ", allowChanges, Now, TimeSpan.FromSeconds(60));
        _handoffs.Setup(h => h.RedeemAsync("hash:code", Now, It.IsAny<CancellationToken>())).ReturnsAsync(handoff);
        _users.Setup(u => u.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(user ?? _staff);
    }

    [Fact]
    public async Task CreateHandoff_StoresOnlyTheHashForOneMinute()
    {
        SupportHandoff? saved = null;
        _handoffs.Setup(h => h.AddAsync(It.IsAny<SupportHandoff>(), It.IsAny<CancellationToken>())).Callback<SupportHandoff, CancellationToken>((h, _) => saved = h);

        var result = await Handlers().Handle(new CreateSupportHandoffCommand(TenantUuid, "Ticket 42", false), CancellationToken.None);

        result.Data!.Code.Should().Be("raw-code");
        saved!.CodeHash.Should().Be("hash:raw-code");
        saved.ExpiresAt.Should().Be(Now.AddSeconds(60));
        saved.UserId.Should().Be(3);
        saved.AllowChanges.Should().BeFalse();
    }

    [Fact]
    public async Task CreateHandoff_WithChangesButNoWritePermission_IsRefused()
    {
        var act = () => Handlers().Handle(new CreateSupportHandoffCommand(TenantUuid, "Ticket 42", true), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
        _handoffs.Verify(h => h.AddAsync(It.IsAny<SupportHandoff>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateHandoff_ForAnUnknownOrganization_IsNotFound()
    {
        var act = () => Handlers().Handle(new CreateSupportHandoffCommand(Guid.NewGuid(), "Ticket 42", false), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Exchange_StartsASessionInTheFirstActiveCompanyWithTheReason()
    {
        Redeems(allowChanges: false);

        var result = await Handlers().Handle(new ExchangeSupportHandoffCommand(" code "), CancellationToken.None);

        var s = result.Data!;
        s.AccessToken.Should().Be("access");
        s.RefreshToken.Should().Be("raw-code");
        s.TenantUuid.Should().Be(TenantUuid);
        s.TenantName.Should().Be("Globex");
        s.CompanyUuid.Should().Be(FirstCompany);
        s.Reason.Should().Be("Ticket 42: payroll");
        s.AllowChanges.Should().BeFalse();
        _tokens.Verify(t => t.GenerateAccessToken(_staff, It.IsAny<IEnumerable<string>>(), It.IsAny<IEnumerable<string>>(), null, It.IsAny<Guid>()));
        _refreshTokens.Verify(r => r.AddAsync(It.Is<RefreshToken>(t => t.TokenHash == "hash:raw-code" && t.ExpiresAt == Now.AddDays(1)), It.IsAny<CancellationToken>()));
        _tenantContext.Verify(t => t.SetSystem());
    }

    [Fact]
    public async Task Exchange_OfAnUsedOrExpiredCode_IsRefused()
    {
        var act = () => Handlers().Handle(new ExchangeSupportHandoffCommand("code"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Exchange_WhenTheWritePermissionWasRemoved_IsRefused()
    {
        Redeems(allowChanges: true);

        var act = () => Handlers().Handle(new ExchangeSupportHandoffCommand("code"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Exchange_WithTheWritePermission_AllowsChanges()
    {
        Redeems(allowChanges: true, Staff(TenancyPermissions.Support, TenancyPermissions.SupportWrite));

        var result = await Handlers().Handle(new ExchangeSupportHandoffCommand("code"), CancellationToken.None);

        result.Data!.AllowChanges.Should().BeTrue();
    }

    [Fact]
    public async Task Exchange_ForAnAccountWithoutSupportPermission_IsRefused()
    {
        Redeems(allowChanges: false, Staff(TenancyPermissions.SupportWrite));

        var act = () => Handlers().Handle(new ExchangeSupportHandoffCommand("code"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Exchange_ForAnInactiveAccount_IsRefused()
    {
        var staff = Staff(TenancyPermissions.Support);
        staff.IsActive = false;
        Redeems(allowChanges: false, staff);

        var act = () => Handlers().Handle(new ExchangeSupportHandoffCommand("code"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("abcd", false)]
    [InlineData("  abcd  ", false)]
    [InlineData("Ticket\n42", false)]
    [InlineData("Ticket 42", true)]
    public void Reason_IsCheckedLikeAStatusReason(string reason, bool valid)
    {
        var text = reason.Replace("\\n", "\n");
        new CreateSupportHandoffCommandValidator().Validate(new CreateSupportHandoffCommand(TenantUuid, text, false)).IsValid.Should().Be(valid);
        new CreateSupportHandoffCommandValidator().Validate(new CreateSupportHandoffCommand(TenantUuid, new string('x', 501), false)).IsValid.Should().BeFalse();
    }
}
