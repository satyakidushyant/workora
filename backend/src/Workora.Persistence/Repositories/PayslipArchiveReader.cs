using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads a run's payslips for printing with no tracking; the tenant and company filters keep it to what the caller may see.</summary>
public class PayslipArchiveReader : IPayslipArchiveReader
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="PayslipArchiveReader"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public PayslipArchiveReader(AppDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<PayslipArchiveRun?> RunAsync(int runId, CancellationToken cancellationToken = default) =>
        await (from r in _dbContext.Set<PayrollRun>().AsNoTracking()
               join c in _dbContext.Set<Company>().AsNoTracking() on r.CompanyId equals c.Id
               where r.Id == runId
               select new PayslipArchiveRun(r.Id, r.Uuid, r.CompanyId, r.PeriodYear, r.PeriodMonth, r.Status, r.RunType, r.Reason,
                   new PayslipIssuer(c.Name, c.Address, c.Email, c.Phone, c.Website, c.TaxId, c.RegistrationNumber, c.LogoFileKey, c.Currency,
                       c.Tan, c.Gstin, c.PfEstablishmentCode, c.EsicEmployerCode)))
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayslipArchiveSlip>> PayslipsAsync(int runId, int? employeeId = null, CancellationToken cancellationToken = default)
    {
        var slips = await _dbContext.Set<Payslip>().AsNoTracking()
            .Where(p => p.PayrollRunId == runId && (employeeId == null || p.EmployeeId == employeeId))
            .OrderBy(p => p.EmployeeCode)
            .Select(p => new
            {
                p.EmployeeId,
                p.EmployeeCode,
                p.EmployeeName,
                p.PaidDays,
                p.LopDays,
                p.GrossSalary,
                p.TotalDeductions,
                p.NetSalary,
                p.PaymentStatus,
                p.PaymentDate,
                Lines = p.Items.OrderBy(i => i.Id).Select(i => new PayslipArchiveLine(i.ComponentName, i.Type, i.Amount)).ToList()
            })
            .ToListAsync(cancellationToken);

        // People who have left since are still on the run's payslips; the run itself was read through the filters. Row-level security
        // keeps this to the tenant.
        var ids = slips.Select(p => p.EmployeeId).Distinct().ToList();
        var people = await _dbContext.Set<Employee>().IgnoreQueryFilters().AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .Select(e => new { e.Id, Designation = e.Designation.Title, Department = e.Department.Name, e.HireDate })
            .ToDictionaryAsync(e => e.Id, cancellationToken);

        return slips.Select(p =>
        {
            people.TryGetValue(p.EmployeeId, out var e);
            return new PayslipArchiveSlip(p.EmployeeCode, p.EmployeeName, e?.Designation, e?.Department, e?.HireDate, p.PaidDays, p.LopDays,
                p.GrossSalary, p.TotalDeductions, p.NetSalary, p.PaymentStatus, p.PaymentDate, p.Lines);
        }).ToList();
    }
}
