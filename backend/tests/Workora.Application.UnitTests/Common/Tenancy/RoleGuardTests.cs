using FluentAssertions;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Tenancy;
using Workora.Domain.Entities;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Errors;

namespace Workora.Application.UnitTests.Common.Tenancy;

public class RoleGuardTests
{
    private static User TenantUser(int tenantId)
    {
        var user = User.Create(EmailAddress.Create($"u{tenantId}@acme.test"), "U", "Ser", "hash");
        user.AssignTenant(tenantId);
        return user;
    }

    private static Role CustomRole(int tenantId)
    {
        var role = Role.Create("Recruiter");
        role.AssignTenant(tenantId);
        return role;
    }

    [Fact]
    public void TenantUser_MayGetSystemRoleAndOwnCustomRole()
    {
        var act = () => RoleGuard.EnsureAssignableTo(TenantUser(7), new[] { Role.Create("HRAdmin", isSystemRole: true), CustomRole(7) });

        act.Should().NotThrow();
    }

    [Fact]
    public void TenantUser_MayNotGetPlatformRole()
    {
        var act = () => RoleGuard.EnsureAssignableTo(TenantUser(7), new[] { Role.Create("SuperAdmin", isSystemRole: true, isPlatformRole: true) });

        act.Should().Throw<TenantAccessException>().Which.ErrorCode.Should().Be(TenancyErrorCodes.RoleNotAssignable);
    }

    [Fact]
    public void TenantUser_MayNotGetAnotherTenantsRole()
    {
        var act = () => RoleGuard.EnsureAssignableTo(TenantUser(7), new[] { CustomRole(8) });

        act.Should().Throw<TenantAccessException>().Which.ErrorCode.Should().Be(TenancyErrorCodes.RoleNotAssignable);
    }

    [Fact]
    public void PlatformUser_MayNotGetTenantCustomRole()
    {
        var platformUser = User.Create(EmailAddress.Create("staff@workora.test"), "S", "Taff", "hash");

        var act = () => RoleGuard.EnsureAssignableTo(platformUser, new[] { CustomRole(7) });

        act.Should().Throw<TenantAccessException>();
    }

    [Theory]
    [InlineData("superadmin.access", true)]
    [InlineData("platform.metrics", true)]
    [InlineData("employees.view", false)]
    [InlineData("tenant.manage", false)]
    public void IsPlatformPermission_DetectsPlatformCodes(string code, bool expected)
    {
        RoleGuard.IsPlatformPermission(code).Should().Be(expected);
    }
}
