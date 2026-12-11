using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="Designation"/> entities.
/// </summary>
public interface IDesignationRepository : IRepository<Designation>
{
    /// <summary>
    /// Gets all designations for a specific department.
    /// </summary>
    /// <param name="departmentId">The department ID.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of designations.</returns>
    Task<IReadOnlyList<Designation>> GetByDepartmentIdAsync(int departmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a designation by its uuid with its department, tracked so the caller can change it.
    /// </summary>
    /// <param name="uuid">The designation uuid.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The designation, or null when the caller cannot see it.</returns>
    Task<Designation?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a designation title is unique within a department.
    /// </summary>
    /// <param name="departmentId">The department ID.</param>
    /// <param name="title">The designation title.</param>
    /// <param name="excludeId">Optional designation ID to exclude when updating.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if unique; otherwise, false.</returns>
    Task<bool> IsTitleUniqueAsync(int departmentId, string title, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of designations with optional department, search, and company filters.
    /// </summary>
    Task<IReadOnlyList<Designation>> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm = null, int? departmentId = null, int? companyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total count of designations matching filters.
    /// </summary>
    Task<int> GetCountAsync(string? searchTerm = null, int? departmentId = null, int? companyId = null, CancellationToken cancellationToken = default);
}
