using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A named set of weekly days off that applies to the branches it is assigned to (FR-12.1). Branches without one
/// follow the company's weekly days off.
/// </summary>
public class WeeklyOffPolicy : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The company the policy belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The company.</summary>
    public Company Company { get; private set; } = null!;

    /// <summary>The policy's name, unique in the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The days off, as the company setting stores them (for example "Sunday,AlternateSaturday").</summary>
    public string Days { get; private set; } = null!;

    /// <summary>The branches that follow the policy.</summary>
    public ICollection<Branch> Branches { get; private set; } = new List<Branch>();

    private WeeklyOffPolicy() { }

    /// <summary>
    /// Creates a policy.
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="name">The name.</param>
    /// <param name="days">The days off in the stored form.</param>
    public static WeeklyOffPolicy Create(int companyId, string name, string days) =>
        new() { CompanyId = companyId, Name = name.Trim(), Days = days, IsActive = true };

    /// <summary>
    /// Changes the name and days.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="days">The days off in the stored form.</param>
    public void Update(string name, string days)
    {
        Name = name.Trim();
        Days = days;
    }
}
