using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for expense claims.
/// </summary>
public class ExpenseClaimRepository : GenericRepository<ExpenseClaim>, IExpenseClaimRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExpenseClaimRepository"/> class.
    /// </summary>
    public ExpenseClaimRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<ExpenseClaim?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExpenseClaims.Include(c => c.Employee).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<ExpenseClaim>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExpenseClaims
            .AsNoTracking()
            .Include(c => c.Employee)
            .Where(c => c.EmployeeId == employeeId)
            .OrderByDescending(c => c.ExpenseDate)
            .ThenByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<ExpenseClaim> Items, int TotalCount)> GetPagedAsync(
        int companyId, ExpenseStatus? status, ExpenseCategory? category, int? managerEmployeeId, string? searchTerm,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ExpenseClaims.AsNoTracking().Include(c => c.Employee).Where(c => c.CompanyId == companyId);
        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (category.HasValue)
        {
            query = query.Where(c => c.Category == category.Value);
        }

        if (managerEmployeeId.HasValue)
        {
            query = query.Where(c => c.Employee.ManagerId == managerEmployeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = $"%{searchTerm.Trim()}%";
            query = query.Where(c => EF.Functions.ILike(c.Employee.FirstName, term) || EF.Functions.ILike(c.Employee.LastName, term)
                || EF.Functions.ILike(c.Employee.EmployeeCode, term) || EF.Functions.ILike(c.Description, term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.Status)
            .ThenByDescending(c => c.ExpenseDate)
            .ThenByDescending(c => c.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<List<ExpenseClaim>> GetPayableAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExpenseClaims
            .Where(c => c.CompanyId == companyId && c.Status == ExpenseStatus.FinanceApproved && c.PayrollRunId == null)
            .OrderBy(c => c.ExpenseDate)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<ExpenseClaim>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExpenseClaims.Where(c => c.PayrollRunId == payrollRunId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<ExpenseClaim>> GetTravelClaimsAsync(int companyId, DateOnly month, IReadOnlyCollection<int> employeeIds,
        CancellationToken cancellationToken = default)
    {
        if (employeeIds.Count == 0) return new List<ExpenseClaim>();
        return await _dbContext.ExpenseClaims.AsNoTracking()
            .Where(c => c.CompanyId == companyId && c.TravelMonth == month && employeeIds.Contains(c.EmployeeId))
            .ToListAsync(cancellationToken);
    }
}
