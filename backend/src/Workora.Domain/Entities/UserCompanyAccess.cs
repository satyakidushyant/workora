using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Grants a tenant user access to one company (legal entity) of their tenant.
/// A tenant user has one row per allowed company and exactly one default row
/// (MultiTenancy_Architecture.md §6.3). TenantAdmin users implicitly have every company.
/// </summary>
public class UserCompanyAccess : TenantEntity
{
    /// <summary>Gets the user.</summary>
    public int UserId { get; private set; }

    /// <summary>Gets the user navigation property.</summary>
    public User User { get; private set; } = null!;

    /// <summary>Gets the company the user may work in.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the company navigation property.</summary>
    public Company Company { get; private set; } = null!;

    /// <summary>Gets a value indicating whether this is the company the user starts in after sign-in.</summary>
    public bool IsDefault { get; private set; }

    private UserCompanyAccess() { }

    /// <summary>Creates a company access grant.</summary>
    public static UserCompanyAccess Create(int userId, int companyId, bool isDefault)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));

        return new UserCompanyAccess
        {
            UserId = userId,
            CompanyId = companyId,
            IsDefault = isDefault
        };
    }
}
