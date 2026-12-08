using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository for employee tax investment declarations.
/// </summary>
public interface ITaxDeclarationRepository : IGenericRepository<TaxDeclaration>
{
    /// <summary>
    /// Gets an employee's declaration for a financial year (tracked), or null.
    /// </summary>
    Task<TaxDeclaration?> GetForEmployeeAsync(int employeeId, int financialYearStart, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a declaration with its employee (tracked).
    /// </summary>
    Task<TaxDeclaration?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the declaration a proof belongs to, with its employee and proofs (tracked), or null.
    /// </summary>
    Task<TaxDeclaration?> GetByProofAsync(int proofId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pages through a company's declarations for a financial year.
    /// </summary>
    Task<(IReadOnlyList<TaxDeclaration> Items, int TotalCount)> GetPagedAsync(
        int companyId,
        int financialYearStart,
        TaxDeclarationStatus? status,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
