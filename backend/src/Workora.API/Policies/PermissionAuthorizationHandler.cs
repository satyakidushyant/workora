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

        // 4. HRAdmin / CompanyAdmin bypass for tenant-level operations, except owner-only permissions.
        var isOwnerPermission = requirement.Permission.StartsWith(PermissionPrefixes.Tenant, StringComparison.OrdinalIgnoreCase) ||
                                requirement.Permission.StartsWith(PermissionPrefixes.Billing, StringComparison.OrdinalIgnoreCase) ||
                                requirement.Permission.Equals(PolicyNames.Company.Create, StringComparison.OrdinalIgnoreCase);

        if ((HasRole(context, RoleNames.HRAdmin) || HasRole(context, RoleNames.CompanyAdmin)) && !isPlatformPermission && !isOwnerPermission)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // 5. Discrete Permission Check (PBAC)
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
