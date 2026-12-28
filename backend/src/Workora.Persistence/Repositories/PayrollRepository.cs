using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for payroll runs and employee payslips.
/// </summary>
public class PayrollRepository : GenericRepository<PayrollRun>, IPayrollRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PayrollRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public PayrollRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayrollRun>> GetRegularRunsForPeriodAsync(int companyId, int month, int year, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<PayrollRun>()
            .AsNoTracking()
            .Include(r => r.Branch)
            .Where(r => r.CompanyId == companyId && r.PeriodMonth == month && r.PeriodYear == year && r.RunType == PayrollRunType.Regular)
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PayrollRun?> GetWithPayslipsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<PayrollRun>()
            .Include(r => r.Branch)
            .Include(r => r.Payslips)
            .ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayrollRun>> GetPagedRunsAsync(int pageNumber, int pageSize, int? companyId = null, PayrollStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<PayrollRun>().AsNoTracking().Include(r => r.Branch).AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(r => r.CompanyId == companyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        return await query
            .OrderByDescending(r => r.PeriodYear)
            .ThenByDescending(r => r.PeriodMonth)
            .ThenBy(r => r.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetRunsCountAsync(int? companyId = null, PayrollStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<PayrollRun>().AsNoTracking().AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(r => r.CompanyId == companyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Payslip?> GetPayslipByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Payslip>()
            .Include(p => p.Items)
            .Include(p => p.Employee)
            .Include(p => p.PayrollRun)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payslip>> GetEmployeePayslipsAsync(int employeeId, int? year = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Payslip>()
            .AsNoTracking()
            .Include(p => p.Items)
            .Include(p => p.PayrollRun)
            .Where(p => p.EmployeeId == employeeId);

        if (year.HasValue)
        {
            query = query.Where(p => p.PayrollRun.PeriodYear == year.Value);
        }

        return await query
            .OrderByDescending(p => p.PayrollRun.PeriodYear)
            .ThenByDescending(p => p.PayrollRun.PeriodMonth)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayrollRun>> GetForStatutoryAsync(int companyId, int month, int year, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<PayrollRun>()
            .AsNoTracking()
            .Include(r => r.Branch)
            .Include(r => r.Payslips).ThenInclude(p => p.Items)
            .Include(r => r.Payslips).ThenInclude(p => p.Employee)
            .AsSplitQuery()
            .Where(r => r.CompanyId == companyId && r.PeriodMonth == month && r.PeriodYear == year
                && r.RunType == PayrollRunType.Regular && r.Status != PayrollStatus.Cancelled)
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payslip>> GetCompanyPayslipsForPeriodAsync(int companyId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Payslip>()
            .AsNoTracking()
            .Include(p => p.Items)
            .Include(p => p.PayrollRun)
            .Where(p => p.PayrollRun.CompanyId == companyId)
            .Where(p => p.PayrollRun.Status == PayrollStatus.Approved || p.PayrollRun.Status == PayrollStatus.Disbursed)
            .Where(p => p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= fromPeriodIndex
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth <= toPeriodIndex)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payslip>> GetEmployeePayslipsForPeriodAsync(int employeeId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Payslip>()
            .AsNoTracking()
            .Include(p => p.Items)
            .Include(p => p.PayrollRun)
            .Where(p => p.EmployeeId == employeeId)
            .Where(p => p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= fromPeriodIndex
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth <= toPeriodIndex)
            .OrderBy(p => p.PayrollRun.PeriodYear)
            .ThenBy(p => p.PayrollRun.PeriodMonth)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Payslip>> GetEarlierRecordPayslipsAsync(int employeeId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default)
    {
        // The earlier company may be one the caller has no access to, so only the company filter is lifted; the tenant's stays.
        var ids = new List<int>();
        var current = employeeId;
        while (ids.Count < CompanyMoveLimits.MaxRecords
               && await _dbContext.Employees.IgnoreQueryFilters([QueryFilters.Company]).Where(e => e.Id == current)
                   .Select(e => e.PreviousEmployeeId).FirstOrDefaultAsync(cancellationToken) is int previous
               && !ids.Contains(previous))
        {
            ids.Add(previous);
            current = previous;
        }

        if (ids.Count == 0) return Array.Empty<Payslip>();
        return await _dbContext.Set<Payslip>()
            .IgnoreQueryFilters([QueryFilters.Company])
            .AsNoTracking()
            .Include(p => p.Items)
            .Include(p => p.PayrollRun)
            .Where(p => ids.Contains(p.EmployeeId))
            .Where(p => p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth >= fromPeriodIndex
                && p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth <= toPeriodIndex)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, int>> GetPayslipCountsAsync(IReadOnlyCollection<int> runIds, CancellationToken cancellationToken = default)
    {
        if (runIds.Count == 0)
        {
            return new Dictionary<int, int>();
        }

        return await _dbContext.Set<Payslip>()
            .AsNoTracking()
            .Where(p => runIds.Contains(p.PayrollRunId))
            .GroupBy(p => p.PayrollRunId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> HasOffCycleRunsAsync(int companyId, int month, int year, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<PayrollRun>()
            .AnyAsync(r => r.CompanyId == companyId && r.PeriodMonth == month && r.PeriodYear == year
                && r.RunType == PayrollRunType.OffCycle && r.Status != PayrollStatus.Cancelled, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetCompanyEmployeesAsync(int companyId, IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.CompanyId == companyId && employeeIds.Contains(e.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string?> GetClosedFinancialYearNameAsync(int companyId, int year, int month, CancellationToken cancellationToken = default)
    {
        var first = new DateOnly(year, month, 1);
        return await _dbContext.Set<FinancialYear>()
            .Where(y => y.CompanyId == companyId && y.IsClosed && y.StartDate <= first && y.EndDate >= first)
            .Select(y => y.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
