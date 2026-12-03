using Workora.Application.Common.Interfaces;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Decides which companies of a tenant a user may work in, and which one they start in
/// (MultiTenancy_Architecture.md §6.3).
/// </summary>
public static class CompanyAccessResolver
{
    /// <summary>The system role that owns a tenant and implicitly has every company.</summary>
    public const string TenantAdminRole = "TenantAdmin";

    /// <summary>
    /// Returns the active companies the user may use (default first), or an empty list when they may use none.
    /// </summary>
    /// <param name="tenant">The user's tenant.</param>
    /// <param name="access">The user's access data, or null if unknown.</param>
    /// <param name="isTenantAdmin">Whether the user holds the TenantAdmin role.</param>
    public static CompanyAccessResult Resolve(TenantInfo tenant, UserAccessInfo? access, bool isTenantAdmin)
    {
        var active = tenant.Companies.Where(c => c.IsActive).OrderBy(c => c.Id).ToList();
        var grants = access?.Grants ?? Array.Empty<CompanyGrant>();

        List<TenantCompanyInfo> allowed;
        if (isTenantAdmin)
        {
            allowed = active;
        }
        else if (grants.Count > 0)
        {
            var granted = grants.Select(g => g.CompanyId).ToHashSet();
            allowed = active.Where(c => granted.Contains(c.Id)).ToList();
        }
        else
        {
            // No grants yet: an employee may use the company of their employee record only.
            allowed = active.Where(c => c.Id == access?.EmployeeCompanyId).ToList();
        }

        if (allowed.Count == 0)
        {
            return new CompanyAccessResult(allowed, null);
        }

        var defaultId = grants.FirstOrDefault(g => g.IsDefault)?.CompanyId;
        var defaultCompany = allowed.FirstOrDefault(c => c.Id == defaultId)
                             ?? allowed.FirstOrDefault(c => c.Id == access?.EmployeeCompanyId)
                             ?? allowed[0];

        return new CompanyAccessResult(allowed, defaultCompany);
    }
}

/// <summary>
/// The companies a user may use and the one they start in.
/// </summary>
/// <param name="Allowed">The allowed active companies.</param>
/// <param name="Default">The default company, or null when none is allowed.</param>
public sealed record CompanyAccessResult(IReadOnlyList<TenantCompanyInfo> Allowed, TenantCompanyInfo? Default)
{
    /// <summary>Finds an allowed company by uuid.</summary>
    public TenantCompanyInfo? Find(Guid companyUuid) => Allowed.FirstOrDefault(c => c.Uuid == companyUuid);
}
