using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Salary arrears owed for months paid before a revision.</summary>
public class SalaryArrearRepository : GenericRepository<SalaryArrear>, ISalaryArrearRepository
{
    /// <summary>Creates the repository.</summary>
    public SalaryArrearRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<SalaryArrear>> GetPayableAsync(int companyId, int beforePeriod, DateTimeOffset approvedBefore, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<SalaryArrear>()
            .Where(a => a.CompanyId == companyId && a.PayrollRunId == null && a.PeriodYear * 12 + a.PeriodMonth < beforePeriod && a.ApprovedAt < approvedBefore)
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<SalaryArrear>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<SalaryArrear>().Where(a => a.PayrollRunId == payrollRunId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<SalaryArrear>> GetForMonthAsync(int companyId, int year, int month, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<SalaryArrear>()
            .Where(a => a.CompanyId == companyId && a.PeriodYear == year && a.PeriodMonth == month)
            .ToListAsync(cancellationToken);
}
