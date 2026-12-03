namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Helpers over <see cref="ITenantContext"/> for handlers that filter by one company.
/// </summary>
public static class TenantContextExtensions
{
    /// <summary>
    /// Returns the company a list or dashboard query should use.
    /// Platform scope may ask for any company (or <c>null</c> for all). A tenant caller gets the requested company
    /// only when it is allowed, otherwise the active company (or the first allowed one in support mode without
    /// <c>X-Company-Id</c>). Without a tenant the result is <c>-1</c>, which matches no row.
    /// </summary>
    /// <param name="context">The tenant context.</param>
    /// <param name="requestedCompanyId">The company id the caller asked for, if any.</param>
    /// <returns>The company id to filter by, or <c>null</c> for every company (platform scope only).</returns>
    public static int? ResolveCompanyId(this ITenantContext context, int? requestedCompanyId = null)
    {
        if (context.BypassTenantFilter)
        {
            return requestedCompanyId;
        }

        if (!context.HasTenant)
        {
            return -1;
        }

        if (requestedCompanyId.HasValue && context.AllowedCompanyIds.Contains(requestedCompanyId.Value))
        {
            return requestedCompanyId;
        }

        var fallback = context.AllowedCompanyIds.Count > 0 ? context.AllowedCompanyIds.Min() : -1;
        return context.CompanyId ?? fallback;
    }
}
