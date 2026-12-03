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

    /// <summary>Returns true when the user currently holds the TenantAdmin role.</summary>
    public static bool IsTenantAdmin(User user) =>
        user.UserRoles.Any(ur => ur.Role != null &&
                                 string.Equals(ur.Role.Name, RoleNames.TenantAdmin, StringComparison.OrdinalIgnoreCase));
}
