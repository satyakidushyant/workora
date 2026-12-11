using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="Branch"/> entities.
/// </summary>
public interface IBranchRepository : IRepository<Branch>
{
    /// <summary>
    /// Gets all branches for a given company.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of branches.</returns>
    Task<IReadOnlyList<Branch>> GetByCompanyIdAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a branch by its uuid with its company, tracked so the caller can change it.
    /// </summary>
    /// <param name="uuid">The branch uuid.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The branch, or null when the caller cannot see it.</returns>
    Task<Branch?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a branch code is unique within a company.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="code">The branch code.</param>
    /// <param name="excludeId">Optional branch ID to exclude when updating.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if unique; otherwise, false.</returns>
    Task<bool> IsCodeUniqueAsync(int companyId, string code, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of branches with optional search term, status, and companyId.
    /// </summary>
    Task<IReadOnlyList<Branch>> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm = null, bool? isActive = null, int? companyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total count of branches matching filters.
    /// </summary>
    Task<int> GetCountAsync(string? searchTerm = null, bool? isActive = null, int? companyId = null, CancellationToken cancellationToken = default);
}
