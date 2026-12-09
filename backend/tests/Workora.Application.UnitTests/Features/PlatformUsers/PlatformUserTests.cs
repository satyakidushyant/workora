using System.Reflection;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.PlatformUsers.Commands;
using Workora.Application.Features.PlatformUsers.Handlers;
using Workora.Application.Features.PlatformUsers.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.PlatformUsers;

/// <summary>Workora staff accounts (FR-04.9).</summary>
public class PlatformUserTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPlatformUserRepository> _staff = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordResetTokenRepository> _tokens = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IAppLinkBuilder> _links = new();
    private readonly Mock<ICurrentUserService> _current = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Dictionary<string, Role> _roles = new();
    private readonly List<PasswordResetToken> _sent = new();
    private readonly User _me;

    public PlatformUserTests()
    {
        foreach (var name in new[] { RoleNames.SuperAdmin, RoleNames.PlatformSupport, RoleNames.PlatformBilling })
        {
            var role = Role.Create(name, isSystemRole: true, isPlatformRole: true);
            role.Id = _roles.Count + 1;
            _roles[name] = role;
        }

        _clock.Setup(c => c.UtcNow).Returns(Now);
        _hasher.Setup(h => h.HashPassword(It.IsAny<string>())).Returns("hash");
        _tokenService.Setup(t => t.HashToken(It.IsAny<string>())).Returns("token-hash");
        _links.Setup(l => l.AdminSetPassword(It.IsAny<string>(), It.IsAny<string>())).Returns("https://admin.test/set-password?token=x");
        _staff.Setup(s => s.GetPlatformRoleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string n, CancellationToken _) => _roles.GetValueOrDefault(n));
        _staff.Setup(s => s.WithOpenInvitationAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<int>());
        _staff.Setup(s => s.SetRoleAsync(It.IsAny<User>(), It.IsAny<Role>(), It.IsAny<CancellationToken>()))
            .Callback<User, Role, CancellationToken>((u, r, _) => GiveRole(u, r)).Returns(Task.CompletedTask);
        _tokens.Setup(t => t.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Callback<PasswordResetToken, CancellationToken>((t, _) => _sent.Add(t)).ReturnsAsync((PasswordResetToken t, CancellationToken _) => t);
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);

        _me = Staff("me@workora.test", RoleNames.SuperAdmin, 1);
        _current.Setup(c => c.UserId).Returns(_me.Uuid);
    }

    private static void GiveRole(User user, Role role)
    {
        var list = (List<UserRole>)typeof(User).GetField("_userRoles", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(user)!;
        list.Clear();
        var link = UserRole.Create(user.Id, role.Id);
        typeof(UserRole).GetProperty("Role")!.SetValue(link, role);
        list.Add(link);
    }

    private User Staff(string email, string role, int id, bool active = true)
    {
        var user = User.Create(EmailAddress.Create(email), "First", "Last", "hash");
        user.Id = id;
        if (!active) user.Deactivate();
        GiveRole(user, _roles[role]);
        _staff.Setup(s => s.GetAsync(user.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        return user;
    }

    private void OtherSuperAdmins(int count) =>
        _staff.Setup(s => s.CountOtherActiveSuperAdminsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(count);

    private PlatformUserHandlers Handler() => new(_staff.Object, _users.Object, _tokens.Object, _hasher.Object, _tokenService.Object, _links.Object,
        _current.Object, _clock.Object, _unitOfWork.Object);

    [Fact]
    public async Task Inviting_creates_an_account_without_an_organization_and_an_admin_invitation()
    {
        User? added = null;
        _users.Setup(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => { added = u; _staff.Setup(s => s.GetAsync(u.Uuid, It.IsAny<CancellationToken>())).ReturnsAsync(u); })
            .ReturnsAsync((User u, CancellationToken _) => u);

        var result = await Handler().Handle(new InvitePlatformUserCommand(" Priya@Workora.test ", "Priya", "Nair", RoleNames.PlatformSupport), CancellationToken.None);

        result.IsSuccess.Should().BeTrue(result.Message);
        added!.TenantId.Should().BeNull();
        result.Data!.Role.Should().Be(RoleNames.PlatformSupport);
        result.Data.InvitationPending.Should().BeTrue();
        _sent.Should().ContainSingle().Which.ExpiresAt.Should().Be(Now.AddDays(7));
        _links.Verify(l => l.AdminSetPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        _links.Verify(l => l.SetPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task An_email_already_in_use_is_refused()
    {
        _staff.Setup(s => s.EmailTakenAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handler().Handle(new InvitePlatformUserCommand("owner@acme.test", "A", "B", RoleNames.PlatformBilling), CancellationToken.None);

        result.Message.Should().Be(PlatformUserMessages.EmailTaken);
        _users.Verify(u => u.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Nobody_changes_or_deactivates_their_own_account()
    {
        OtherSuperAdmins(3);

        (await Handler().Handle(new ChangePlatformUserRoleCommand(_me.Uuid, RoleNames.PlatformSupport), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.NotYourself);
        (await Handler().Handle(new SetPlatformUserActiveCommand(_me.Uuid, false), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.NotYourself);
        _me.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task The_last_active_SuperAdmin_keeps_the_role_and_stays_active()
    {
        var other = Staff("ravi@workora.test", RoleNames.SuperAdmin, 2);
        OtherSuperAdmins(0);

        (await Handler().Handle(new ChangePlatformUserRoleCommand(other.Uuid, RoleNames.PlatformBilling), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.LastSuperAdmin);
        (await Handler().Handle(new SetPlatformUserActiveCommand(other.Uuid, false), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.LastSuperAdmin);
        other.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Changing_a_role_signs_them_out_everywhere()
    {
        var other = Staff("ravi@workora.test", RoleNames.SuperAdmin, 2);
        OtherSuperAdmins(1);
        var version = other.SecurityVersion;

        var result = await Handler().Handle(new ChangePlatformUserRoleCommand(other.Uuid, RoleNames.PlatformSupport), CancellationToken.None);

        result.IsSuccess.Should().BeTrue(result.Message);
        result.Data!.Role.Should().Be(RoleNames.PlatformSupport);
        other.SecurityVersion.Should().Be(version + 1);
        (await Handler().Handle(new ChangePlatformUserRoleCommand(other.Uuid, RoleNames.PlatformSupport), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.AlreadyInRole);
    }

    [Fact]
    public async Task Deactivating_signs_them_out_and_reactivating_lets_them_back()
    {
        var other = Staff("asha@workora.test", RoleNames.PlatformBilling, 3);
        var version = other.SecurityVersion;

        var off = await Handler().Handle(new SetPlatformUserActiveCommand(other.Uuid, false), CancellationToken.None);
        off.IsSuccess.Should().BeTrue(off.Message);
        other.IsActive.Should().BeFalse();
        other.SecurityVersion.Should().Be(version + 1);

        (await Handler().Handle(new SetPlatformUserActiveCommand(other.Uuid, false), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.AlreadyInactive);
        (await Handler().Handle(new ResendPlatformInvitationCommand(other.Uuid), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.InactiveCannotBeInvited);

        (await Handler().Handle(new SetPlatformUserActiveCommand(other.Uuid, true), CancellationToken.None)).IsSuccess.Should().BeTrue();
        other.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task A_new_invitation_can_be_sent()
    {
        var other = Staff("asha@workora.test", RoleNames.PlatformBilling, 3);

        var result = await Handler().Handle(new ResendPlatformInvitationCommand(other.Uuid), CancellationToken.None);

        result.IsSuccess.Should().BeTrue(result.Message);
        _sent.Should().ContainSingle().Which.UserId.Should().Be(3);
    }

    [Fact]
    public async Task An_unknown_account_is_not_found()
    {
        (await Handler().Handle(new SetPlatformUserActiveCommand(Guid.NewGuid(), false), CancellationToken.None))
            .Message.Should().Be(PlatformUserMessages.NotFound);
    }

    [Fact]
    public void Only_the_three_platform_roles_are_accepted()
    {
        var validator = new InvitePlatformUserCommandValidator();

        validator.Validate(new InvitePlatformUserCommand("a@b.test", "A", "B", RoleNames.TenantAdmin)).Errors
            .Should().Contain(e => e.ErrorMessage == PlatformUserMessages.RoleInvalid);
        validator.Validate(new InvitePlatformUserCommand("a@b.test", "A", "B", "superadmin")).IsValid.Should().BeFalse();
        validator.Validate(new InvitePlatformUserCommand("not-an-email", "A", "B", RoleNames.SuperAdmin)).Errors
            .Should().Contain(e => e.ErrorMessage == PlatformUserMessages.EmailInvalid);
        validator.Validate(new InvitePlatformUserCommand("a@b.test", "A", "B", RoleNames.PlatformBilling)).IsValid.Should().BeTrue();
    }
}
