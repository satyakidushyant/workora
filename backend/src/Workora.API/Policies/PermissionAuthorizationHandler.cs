using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Workora.Shared.Constants.Authorization;

namespace Workora.API.Policies;

/// <summary>
/// Evaluates whether the current user satisfies a given <see cref="PermissionRequirement"/>.
/// Supports SuperAdmin master role bypass and discrete PBAC permission claim checks.
/// </summary>
public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    /// <summary>
    /// Evaluates the authorization requirement asynchronously against current user claims and roles.
    /// </summary>
    /// <param name="context">The authorization handler context.</param>
    /// <param name="requirement">The permission requirement to evaluate.</param>
    /// <returns>A completed task representing the asynchronous evaluation.</returns>
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        // 1. SuperAdmin Role Bypass (Tier 1 Global Platform Authority)
        if (context.User.IsInRole(RoleNames.SuperAdmin) ||
            context.User.HasClaim(c => c.Type == ClaimTypes.Role && c.Value == RoleNames.SuperAdmin) ||
            context.User.HasClaim(c => c.Type == ClaimNames.Role && c.Value == RoleNames.SuperAdmin) ||
            context.User.HasClaim(c => c.Type == ClaimNames.Permission && c.Value == PolicyNames.Superadmin.Access))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // 2. Base Self-Service Authentication Policies (Any valid authenticated user)
        if (requirement.Permission.StartsWith(PermissionPrefixes.Auth, StringComparison.OrdinalIgnoreCase) &&
            context.User.Identity?.IsAuthenticated == true)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // 3. Tenant owner (TenantAdmin): every tenant permission, never platform ones.
        var isPlatformPermission = requirement.Permission.StartsWith(PermissionPrefixes.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
                                   requirement.Permission.StartsWith(PermissionPrefixes.Platform, StringComparison.OrdinalIgnoreCase);

        if (HasRole(context, RoleNames.TenantAdmin) && !isPlatformPermission)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Every other role, HRAdmin included, gets exactly the permissions it holds: an HR admin is not an owner, and the
        // portal already shows HR only what their role allows.

        // 4. Discrete Permission Check (PBAC)
        if (context.User.HasClaim(c => c.Type == ClaimNames.Permission && string.Equals(c.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase)) ||
            context.User.HasClaim(c => c.Type == ClaimNames.Permissions && string.Equals(c.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    private static bool HasRole(AuthorizationHandlerContext context, string role) =>
        context.User.IsInRole(role) ||
        context.User.HasClaim(c => (c.Type == ClaimTypes.Role || c.Type == ClaimNames.Role) && c.Value == role);
}
