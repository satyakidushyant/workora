using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="Company"/> entities.
/// </summary>
public interface ICompanyRepository : IRepository<Company>
{
    /// <summary>
    /// Gets the primary or first active company profile.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The company entity if found; otherwise, null.</returns>
    Task<Company?> GetDefaultCompanyAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the company's employees who have not left (active, on probation or on leave).
    /// </summary>
    Task<int> CountCurrentEmployeesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a company code is unique across all companies.
    /// </summary>
    /// <param name="code">The company code.</param>
    /// <param name="excludeId">Optional company ID to exclude when updating.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if unique; otherwise, false.</returns>
    Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a list of all active companies.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of company entities.</returns>
    Task<IReadOnlyList<Company>> GetAllCompaniesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a company by its registered corporate email address or website domain.
    /// </summary>
    /// <param name="email">The user email to match against company email or domain.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matched company if found; otherwise, null.</returns>
    Task<Company?> GetByEmailOrDomainAsync(string email, CancellationToken cancellationToken = default);
}
