using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Works out the tenant and active company that go into a user's access token at sign-in and refresh.
/// See MultiTenancy_Architecture.md §4.
/// </summary>
public static class SessionTenantClaims
{
    /// <summary>
    /// Returns the tenant claims for <paramref name="user"/>, or <c>null</c> for a platform user (no tenant).
    /// Throws <see cref="TenantAccessException"/> when the tenant is missing or does not allow sign-in.
    /// </summary>
    /// <param name="user">The authenticated user.</param>
    /// <param name="snapshots">The tenant snapshot provider.</param>
    /// <param name="preferredCompanyUuid">The company the session used before (refresh), if any.</param>
    /// <param name="ct">The cancellation token.</param>
    public static async Task<TokenTenantClaims?> ResolveAsync(
        User user,
        ITenantSnapshotProvider snapshots,
        Guid? preferredCompanyUuid,
        CancellationToken ct)
    {
        if (user.TenantId is null)
        {
            return null;
        }

        var tenant = await snapshots.GetByIdAsync(user.TenantId.Value, ct)
                     ?? throw new TenantAccessException(401, TenancyErrorCodes.TenantNotFound, "Your organization was not found.");

        EnsureSignInAllowed(tenant);

        var activeCompanies = tenant.Companies.Where(c => c.IsActive).ToList();

        TenantCompanyInfo? company = null;
        if (preferredCompanyUuid is { } preferred)
        {
            company = activeCompanies.FirstOrDefault(c => c.Uuid == preferred);
        }

        if (company == null)
        {
            var employeeCompanyId = await snapshots.GetEmployeeCompanyIdOfUserAsync(user.Id, ct);
            company = activeCompanies.FirstOrDefault(c => c.Id == employeeCompanyId);
        }

        company ??= activeCompanies.OrderBy(c => c.Id).FirstOrDefault();

        return new TokenTenantClaims(tenant.Uuid, company?.Uuid);
    }

    /// <summary>
    /// Throws when the tenant's status does not allow its users to sign in or use the API.
    /// </summary>
    public static void EnsureSignInAllowed(TenantInfo tenant)
    {
        if (tenant.AllowsSignIn)
        {
            return;
        }

        throw tenant.Status switch
        {
            TenantStatus.Cancelled => new TenantAccessException(403, TenancyErrorCodes.TenantCancelled, "Your organization's account has been cancelled."),
            TenantStatus.Suspended => new TenantAccessException(403, TenancyErrorCodes.TenantSuspended, "Your organization's account is suspended. Please contact support."),
            _ => new TenantAccessException(403, TenancyErrorCodes.TenantSuspended, "Your organization's account is not active yet.")
        };
    }
}
