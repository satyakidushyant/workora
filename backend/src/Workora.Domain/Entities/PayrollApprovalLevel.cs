using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// One level of a company's payroll approval chain (FR-28.3), for example HR, then Finance, then Leadership. A calculated run is signed
/// level by level by people holding the level's role; the last signature approves it.
/// </summary>
public class PayrollApprovalLevel : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the position in the chain, from 1.</summary>
    public int Level { get; private set; }

    /// <summary>Gets the level's name, for example "Finance".</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets the role whose holders sign this level.</summary>
    public int RoleId { get; private set; }

    private PayrollApprovalLevel() { }

    /// <summary>A level of the company's chain.</summary>
    public static PayrollApprovalLevel Create(int companyId, int level, string name, int roleId) => new()
    {
        CompanyId = companyId,
        Level = level,
        Name = name.Trim(),
        RoleId = roleId,
        IsActive = true
    };

    /// <summary>Gives the level another name and role.</summary>
    public void Change(string name, int roleId)
    {
        Name = name.Trim();
        RoleId = roleId;
    }
}
