using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for employee loans.
/// </summary>
public class LoanRepository : GenericRepository<LoanRecord>, ILoanRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoanRepository"/> class.
    /// </summary>
    public LoanRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<LoanRecord?> GetWithSchedulesAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanRecords
            .Include(l => l.Employee)
            .Include(l => l.EmiSchedules)
            .AsSplitQuery()
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<LoanRecord>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanRecords
            .AsNoTracking()
            .Include(l => l.Employee)
            .Include(l => l.EmiSchedules)
            .AsSplitQuery()
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<LoanRecord> Items, int TotalCount)> GetPagedAsync(
        int companyId, LoanStatus? status, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.LoanRecords.AsNoTracking().Include(l => l.Employee).Where(l => l.CompanyId == companyId);
        if (status.HasValue)
        {
            query = query.Where(l => l.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = $"%{searchTerm.Trim()}%";
            query = query.Where(l => EF.Functions.ILike(l.Employee.FirstName, term) || EF.Functions.ILike(l.Employee.LastName, term)
                || EF.Functions.ILike(l.Employee.EmployeeCode, term));
        }

        var total = await query.CountAsync(cancellationToken);
        // The schedule gives the list its next instalment and progress.
        var items = await query
            .Include(l => l.EmiSchedules)
            .OrderBy(l => l.Status)
            .ThenByDescending(l => l.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<List<LoanEmiSchedule>> GetDueEmisAsync(int companyId, DateOnly upTo, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanEmiSchedules
            .Include(e => e.LoanRecord)
            .Where(e => !e.IsPaid && e.SettledOn == null && e.DueDate <= upTo
                && e.LoanRecord.CompanyId == companyId && e.LoanRecord.Status == LoanStatus.Active)
            .OrderBy(e => e.LoanRecordId)
            .ThenBy(e => e.InstallmentNumber)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<LoanEmiSchedule>> GetEmisPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanEmiSchedules
            .Include(e => e.LoanRecord)
            .Where(e => e.PayrollRunId == payrollRunId)
            .ToListAsync(cancellationToken);
    }
}
