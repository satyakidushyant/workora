using AutoMapper;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.DTOs;
using Workora.Application.Features.Users.Handlers;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Users;

/// <summary>
/// Only the owner (TenantAdmin) or platform support gives or takes away the owner role; an HR admin who may assign
/// roles cannot make anyone an owner.
/// </summary>
public class OwnerRoleTests
{
    private readonly Mock<ICurrentUserService> _me = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IRoleRepository> _roles = new();
    private readonly Mock<IUserRepository> _users = new();

    public OwnerRoleTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _users.Setup(r => r.IsEmailUniqueAsync(It.IsAny<EmailAddress>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private void SignedInAs(string role) => _me.Setup(m => m.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);

    private void RoleExists(int id, string name, bool platform = false)
    {
        var role = Role.Create(name, isSystemRole: true, isPlatformRole: platform);
        typeof(Role).GetProperty("Id")!.SetValue(role, id);
        _roles.Setup(r => r.GetByUuidAsync(FakeEntityIdResolver.Uuid(id), It.IsAny<CancellationToken>())).ReturnsAsync(role);
    }

    private Task<Workora.Shared.Responses.ApiResponse<UserDto>> Create(int roleId)
    {
        var mapper = new Mock<IMapper>();
        mapper.Setup(m => m.Map<UserDto>(It.IsAny<User>())).Returns(new UserDto());
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.HashPassword(It.IsAny<string>())).Returns("hash");
        var handler = new CreateUserCommandHandler(_users.Object, _roles.Object, new Mock<IEmployeeRepository>().Object,
            new Mock<ICompanyRepository>().Object, new Mock<IUnitOfWork>().Object, hasher.Object, mapper.Object,
            new Mock<IUserCompanyAccessRepository>().Object, _tenant.Object, _me.Object, new FakeEntityIdResolver());
        return handler.Handle(new CreateUserCommand("new@example.test", "New", "User", "Secret123!", RoleId: FakeEntityIdResolver.Uuid(roleId)), CancellationToken.None);
    }

    [Fact]
    public async Task Hr_admin_cannot_add_an_owner()
    {
        SignedInAs(RoleNames.HRAdmin);
        RoleExists(1, RoleNames.TenantAdmin);

        var act = () => Create(1);

        (await act.Should().ThrowAsync<TenantAccessException>()).Which.ErrorCode.Should().Be(TenancyErrorCodes.OwnerRoleOwnerOnly);
        _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Owner_can_add_another_owner()
    {
        SignedInAs(RoleNames.TenantAdmin);
        RoleExists(1, RoleNames.TenantAdmin);

        (await Create(1)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Hr_admin_can_add_an_employee_login()
    {
        SignedInAs(RoleNames.HRAdmin);
        RoleExists(5, RoleNames.Employee);

        (await Create(5)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task A_platform_role_or_unknown_role_is_refused()
    {
        SignedInAs(RoleNames.TenantAdmin);
        RoleExists(9, RoleNames.SuperAdmin, platform: true);

        (await Create(9)).Message.Should().Be(RoleMessages.NotFound);
        (await Create(77)).Message.Should().Be(RoleMessages.NotFound);
        _users.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Someone_who_is_not_the_owner_cannot_give_or_take_away_the_owner_role(bool had, bool gets)
    {
        var act = () => TenantAdminGuard.EnsureCallerMayChangeOwnerRole(callerIsOwner: false, had, gets);
        act.Should().Throw<TenantAccessException>().Which.ErrorCode.Should().Be(TenancyErrorCodes.OwnerRoleOwnerOnly);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Other_role_changes_are_fine_for_anyone_who_may_assign_roles(bool had, bool gets)
    {
        var act = () => TenantAdminGuard.EnsureCallerMayChangeOwnerRole(callerIsOwner: false, had, gets);
        act.Should().NotThrow();
    }

    [Fact]
    public void Platform_support_counts_as_the_owner()
    {
        _tenant.Setup(t => t.IsPlatformUser).Returns(true);
        TenantAdminGuard.CallerIsOwner(_me.Object, _tenant.Object).Should().BeTrue();
        _tenant.Setup(t => t.IsPlatformUser).Returns(false);
        SignedInAs(RoleNames.HRAdmin);
        TenantAdminGuard.CallerIsOwner(_me.Object, _tenant.Object).Should().BeFalse();
    }
}
