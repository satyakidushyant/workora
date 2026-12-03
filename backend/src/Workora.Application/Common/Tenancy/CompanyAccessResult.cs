using Workora.Application.Common.Interfaces;

namespace Workora.Application.Common.Tenancy;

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
