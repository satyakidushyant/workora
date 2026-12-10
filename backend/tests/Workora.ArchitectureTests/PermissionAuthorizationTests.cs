using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Workora.API.Policies;
using Workora.Shared.Constants.Authorization;

namespace Workora.ArchitectureTests;

/// <summary>
/// Endpoint permission checks: a role gets exactly the permissions it holds, except the owner and platform admins.
/// </summary>
public class PermissionAuthorizationTests
{
    private static async Task<bool> Allowed(string permission, string role, params string[] held)
    {
        var claims = new List<Claim> { new(ClaimNames.Role, role), new(ClaimTypes.Role, role) };
        claims.AddRange(held.Select(p => new Claim(ClaimNames.Permission, p)));
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var requirement = new PermissionRequirement(permission);
        var context = new AuthorizationHandlerContext(new[] { requirement }, user, null);
        await new PermissionAuthorizationHandler().HandleAsync(context);
        return context.HasSucceeded;
    }

    [Theory]
    [InlineData("payroll.approve")]
    [InlineData("payroll.manage")]
    [InlineData("loans.approve")]
    [InlineData("roles.create")]
    [InlineData("roles.manage-permissions")]
    [InlineData("settings.manage")]
    [InlineData("expenses.finance")]
    public async Task Hr_admin_cannot_use_a_permission_its_role_does_not_hold(string permission)
    {
        (await Allowed(permission, RoleNames.HRAdmin, "employees.view", "loans.review")).Should().BeFalse();
    }

    [Fact]
    public async Task Hr_admin_can_use_the_permissions_its_role_holds()
    {
        (await Allowed("loans.review", RoleNames.HRAdmin, "employees.view", "loans.review")).Should().BeTrue();
    }

    [Fact]
    public async Task Owner_can_use_every_tenant_permission_but_no_platform_one()
    {
        (await Allowed("payroll.approve", RoleNames.TenantAdmin)).Should().BeTrue();
        (await Allowed("superadmin.access", RoleNames.TenantAdmin)).Should().BeFalse();
    }
}
