using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads payroll across companies with no tracking; the tenant filter and row-level security keep it to the caller's tenant.</summary>
public class ConsolidatedPayrollReader : IConsolidatedPayrollReader
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="ConsolidatedPayrollReader"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public ConsolidatedPayrollReader(AppDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<IReadOnlyList<ConsolidatedCompanyRow>> CompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Company>().AsNoTracking()
            .Where(c => companyIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new ConsolidatedCompanyRow(c.Id, c.Name, c.Uuid))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ConsolidatedRunRow>> RunsAsync(IReadOnlyCollection<int> companyIds, int fromKey, int toKey,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PayrollRun>().AsNoTracking()
            .Where(r => companyIds.Contains(r.CompanyId) && r.Status != PayrollStatus.Cancelled
                && r.PeriodYear * 100 + r.PeriodMonth >= fromKey && r.PeriodYear * 100 + r.PeriodMonth <= toKey)
            .Select(r => new ConsolidatedRunRow(r.Id, r.CompanyId, r.PeriodYear, r.PeriodMonth, r.Status, r.RunType))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ConsolidatedPayslipRow>> PayslipsAsync(IReadOnlyCollection<int> runIds, ConsolidatedPayslipCodes codes,
        CancellationToken cancellationToken = default)
    {
        if (runIds.Count == 0) return Array.Empty<ConsolidatedPayslipRow>();
        var basic = codes.Basic.ToUpperInvariant();
        var reimbursement = codes.Reimbursement.ToUpperInvariant();
        var pf = codes.Pf.ToUpperInvariant();
        var esi = codes.Esi.ToUpperInvariant();
        return await _dbContext.Set<Payslip>().AsNoTracking()
            .Where(p => runIds.Contains(p.PayrollRunId))
            .Select(p => new ConsolidatedPayslipRow(p.PayrollRunId, p.GrossSalary, p.TotalDeductions, p.NetSalary, p.PfWages, p.EsiWages,
                p.Items.Where(i => i.ComponentCode.ToUpper() == basic).Sum(i => i.Amount),
                p.Items.Where(i => i.ComponentCode.ToUpper() == reimbursement).Sum(i => i.Amount),
                p.Items.Where(i => i.ComponentCode.ToUpper() == pf).Sum(i => i.Amount),
                p.Items.Where(i => i.ComponentCode.ToUpper() == esi).Sum(i => i.Amount)))
            .ToListAsync(cancellationToken);
    }
}
