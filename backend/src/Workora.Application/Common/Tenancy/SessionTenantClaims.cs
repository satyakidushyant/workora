using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Works out the tenant and active company that go into a user's access token at sign-in and refresh.
/// See MultiTenancy_Architecture.md §4.
/// </summary>
public static class SessionTenantClaims
{
    /// <summary>
    /// Returns the tenant claims for <paramref name="user"/>, or <c>null</c> for a platform user (no tenant).
    /// The active company is <paramref name="preferredCompanyUuid"/> when the user may use it, otherwise their default company.
    /// Throws <see cref="TenantAccessException"/> when the tenant is missing or does not allow sign-in, and when
    /// <paramref name="requirePreferred"/> is set but the preferred company is not allowed.
    /// </summary>
    /// <param name="user">The authenticated user.</param>
    /// <param name="roles">The user's role names.</param>
    /// <param name="snapshots">The tenant snapshot provider.</param>
    /// <param name="preferredCompanyUuid">The company asked for (refresh or switch-company), if any.</param>
    /// <param name="requirePreferred">Whether the preferred company must be used (switch-company).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async Task<TokenTenantClaims?> ResolveAsync(
        User user,
        IEnumerable<string> roles,
        ITenantSnapshotProvider snapshots,
        Guid? preferredCompanyUuid,
        bool requirePreferred,
        CancellationToken cancellationToken)
    {
        if (user.TenantId is null)
        {
            if (requirePreferred)
            {
                throw new TenantAccessException(400, TenancyErrorCodes.CompanyAccessDenied,
                    TenancyMessages.PlatformUsersDoNotHaveActive);
            }

            return null;
        }

        var tenant = await snapshots.GetByIdAsync(user.TenantId.Value, cancellationToken)
                     ?? throw new TenantAccessException(401, TenancyErrorCodes.TenantNotFound, TenancyMessages.YourOrganizationWasNotFound);

        var isTenantAdmin = roles.Contains(RoleNames.TenantAdmin, StringComparer.OrdinalIgnoreCase);
        EnsureSignInAllowed(tenant, isTenantAdmin);

        var access = await snapshots.GetUserAccessAsync(user.Uuid, cancellationToken);
        var companies = CompanyAccessResolver.Resolve(tenant, access, isTenantAdmin);

        TenantCompanyInfo? company = null;
        if (preferredCompanyUuid is { } preferred)
        {
            company = companies.Find(preferred);
            if (company == null && requirePreferred)
            {
                throw new TenantAccessException(403, TenancyErrorCodes.CompanyAccessDenied,
                    TenancyMessages.YouDoNotHaveAccessTo);
            }
        }

        company ??= companies.Default;

        return new TokenTenantClaims(tenant.Uuid, company?.Uuid);
    }

    /// <summary>
    /// Throws when the tenant's status does not allow its users to sign in or use the API.
    /// A TenantAdmin of a suspended tenant may still sign in (to reach the billing page); the API middleware
    /// limits what they can call.
    /// </summary>
    public static void EnsureSignInAllowed(TenantInfo tenant, bool isTenantAdmin = false)
    {
        if (tenant.AllowsSignIn || (isTenantAdmin && tenant.Status == TenantStatus.Suspended))
        {
            return;
        }

        throw tenant.Status switch
        {
            TenantStatus.Cancelled => new TenantAccessException(403, TenancyErrorCodes.TenantCancelled, TenancyMessages.YourOrganizationsAccountHasBeenCancelled),
            TenantStatus.Suspended => new TenantAccessException(403, TenancyErrorCodes.TenantSuspended, TenancyMessages.YourOrganizationsAccountIsSuspendedPlease),
            _ => new TenantAccessException(403, TenancyErrorCodes.TenantSuspended, TenancyMessages.YourOrganizationsAccountIsNotActive)
        };
    }
}
