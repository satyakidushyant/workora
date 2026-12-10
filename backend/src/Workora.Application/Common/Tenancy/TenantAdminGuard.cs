using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Exceptions;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Keeps at least one active TenantAdmin in every tenant (MultiTenancy_Architecture.md §6.2).
/// </summary>
public static class TenantAdminGuard
{
    /// <summary>
    /// Throws when <paramref name="user"/> is the last active TenantAdmin of their tenant
    /// and is about to lose that role, be deactivated or be deleted.
    /// </summary>
    public static async Task EnsureNotLastAdminAsync(User user, IUserRepository users, CancellationToken cancellationToken)
    {
        if (user.TenantId is not { } tenantId || !IsTenantAdmin(user))
        {
            return;
        }

        if (!await users.HasOtherActiveUserInRoleAsync(tenantId, RoleNames.TenantAdmin, user.Id, cancellationToken))
        {
            throw new TenantAccessException(409, TenancyErrorCodes.LastTenantAdmin,
                TenancyMessages.OrganizationMustKeepAtLeastOne);
        }
    }

    /// <summary>
    /// Throws when someone who is not the owner gives or takes away the TenantAdmin role: an HR admin who may assign
    /// roles must not be able to make themselves or anyone else an owner.
    /// </summary>
    /// <param name="callerIsOwner">True for a TenantAdmin, or platform support acting in the tenant.</param>
    /// <param name="hadOwnerRole">The user held TenantAdmin before the change.</param>
    /// <param name="getsOwnerRole">The user holds TenantAdmin after the change.</param>
    public static void EnsureCallerMayChangeOwnerRole(bool callerIsOwner, bool hadOwnerRole, bool getsOwnerRole)
    {
        if (hadOwnerRole != getsOwnerRole && !callerIsOwner)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.OwnerRoleOwnerOnly, TenancyMessages.OnlyOwnerChangesOwnerRole);
        }
    }

    /// <summary>True when the caller may change who holds the TenantAdmin role.</summary>
    public static bool CallerIsOwner(ICurrentUserService currentUser, ITenantContext tenantContext) =>
        tenantContext.IsPlatformUser || currentUser.IsInRole(RoleNames.TenantAdmin);

    /// <summary>Returns true when the user currently holds the TenantAdmin role.</summary>
    public static bool IsTenantAdmin(User user) =>
        user.UserRoles.Any(ur => ur.Role != null &&
                                 string.Equals(ur.Role.Name, RoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));
}
