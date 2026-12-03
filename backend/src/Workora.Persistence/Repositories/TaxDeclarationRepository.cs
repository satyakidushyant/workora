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
    public async Task<TaxDeclaration?> GetForEmployeeAsync(int employeeId, int financialYearStart, CancellationToken ct = default)
    {
        return await _dbContext.TaxDeclarations
            .Include(d => d.Employee)
            .FirstOrDefaultAsync(d => d.EmployeeId == employeeId && d.FinancialYearStart == financialYearStart, ct);
    }

    /// <inheritdoc />
    public async Task<TaxDeclaration?> GetWithEmployeeAsync(int id, CancellationToken ct = default)
    {
        return await _dbContext.TaxDeclarations
            .Include(d => d.Employee)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<TaxDeclaration> Items, int TotalCount)> GetPagedAsync(
        int companyId,
        int financialYearStart,
        TaxDeclarationStatus? status,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _dbContext.TaxDeclarations
            .AsNoTracking()
            .Include(d => d.Employee)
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

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(d => d.Status)
            .ThenByDescending(d => d.SubmittedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }
}
