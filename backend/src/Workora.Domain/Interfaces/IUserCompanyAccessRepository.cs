using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Reads and replaces a user's company access grants.
/// </summary>
public interface IUserCompanyAccessRepository
{
    /// <summary>Gets the user's grants (within the current tenant scope).</summary>
    Task<IReadOnlyList<UserCompanyAccess>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces all grants of the user with <paramref name="companyIds"/>; <paramref name="defaultCompanyId"/> becomes the default.
    /// </summary>
    Task ReplaceAsync(int userId, IReadOnlyCollection<int> companyIds, int defaultCompanyId, CancellationToken cancellationToken = default);
}
