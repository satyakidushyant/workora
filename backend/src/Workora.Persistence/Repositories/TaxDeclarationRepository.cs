using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for employee tax investment declarations.
/// </summary>
public class TaxDeclarationRepository : GenericRepository<TaxDeclaration>, ITaxDeclarationRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TaxDeclarationRepository"/> class.
    /// </summary>
    public TaxDeclarationRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<TaxDeclaration?> GetForEmployeeAsync(int employeeId, int financialYearStart, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TaxDeclarations
            .Include(d => d.Employee)
            .Include(d => d.Proofs)
            .FirstOrDefaultAsync(d => d.EmployeeId == employeeId && d.FinancialYearStart == financialYearStart, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TaxDeclaration?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TaxDeclarations
            .Include(d => d.Employee)
            .Include(d => d.Proofs)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TaxDeclaration?> GetByProofAsync(int proofId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TaxDeclarations
            .Include(d => d.Employee)
            .Include(d => d.Proofs)
            .FirstOrDefaultAsync(d => d.Proofs.Any(p => p.Id == proofId), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<TaxDeclaration> Items, int TotalCount)> GetPagedAsync(
        int companyId,
        int financialYearStart,
        TaxDeclarationStatus? status,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TaxDeclarations
            .AsNoTracking()
            .Include(d => d.Employee)
            .Include(d => d.Proofs)
            .Where(d => d.CompanyId == companyId && d.FinancialYearStart == financialYearStart);

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = $"%{searchTerm.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.Employee.FirstName, term) ||
                EF.Functions.ILike(d.Employee.LastName, term) ||
                EF.Functions.ILike(d.Employee.EmployeeCode, term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(d => d.Status)
            .ThenByDescending(d => d.SubmittedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}
