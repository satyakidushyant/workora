using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Weekly-off policies and the branches assigned to them.
/// </summary>
public interface IWeeklyOffPolicyRepository : IRepository<WeeklyOffPolicy>
{
    /// <summary>
    /// The company's policies by name, with their branches (read only).
    /// </summary>
    Task<IReadOnlyList<WeeklyOffPolicy>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when another policy of the company has the name (case ignored).
    /// </summary>
    Task<bool> IsNameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's branches, tracked, for assigning policies.
    /// </summary>
    Task<IReadOnlyList<Branch>> GetBranchesForAssignmentAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The policy a branch follows, or null.
    /// </summary>
    Task<WeeklyOffPolicy?> GetForBranchAsync(int branchId, CancellationToken cancellationToken = default);
}
