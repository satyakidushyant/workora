using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Seeds the default masters of a new company (MultiTenancy_Architecture.md §9.2 step 4): the tenant's current
/// financial year (if missing), the General shift, default leave types and the national holidays of this year.
/// The company must already be saved (it needs an id). Every row is stamped with <paramref name="tenantId"/>
/// explicitly, so this also works in the platform scope used by organization registration.
/// </summary>
public interface ICompanyProvisioner
{
    /// <summary>
    /// Adds the default masters for <paramref name="company"/> (not saved; the caller saves).
    /// </summary>
    /// <param name="company">The saved company.</param>
    /// <param name="tenantId">The company's tenant.</param>
    /// <param name="today">The current date.</param>
    /// <param name="tenantIsNew">True for a brand-new tenant (skips the lookup for an existing financial year).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task SeedAsync(Company company, int tenantId, DateOnly today, bool tenantIsNew, CancellationToken cancellationToken);
}
