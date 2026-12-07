using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Repositories;

/// <summary>Salary revisions and what deciding them needs.</summary>
public class SalaryRevisionRepository : GenericRepository<SalaryRevision>, ISalaryRevisionRepository
{
    /// <summary>Initializes a new instance of the repository.</summary>
    public SalaryRevisionRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<SalaryRevision> WithDetails() =>
        _dbContext.Set<SalaryRevision>()
            .Include(r => r.Employee).ThenInclude(e => e.Department)
            .Include(r => r.CurrentStructure)
            .Include(r => r.NewStructure)
            .Include(r => r.Arrears);

    /// <inheritdoc />
    public async Task<List<SalaryRevision>> GetForCompanyAsync(int companyId, SalaryRevisionStatus? status, int? employeeId,
        CancellationToken cancellationToken = default) =>
        await WithDetails()
            .Where(r => r.CompanyId == companyId && (status == null || r.Status == status) && (employeeId == null || r.EmployeeId == employeeId))
            .OrderByDescending(r => r.ProposedAt).ThenByDescending(r => r.Id)
            .Take(SalaryRevisionLimits.MaxListed)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<SalaryRevision?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default) =>
        WithDetails().FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<HashSet<int>> GetEmployeesWithOpenRevisionAsync(int companyId, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<SalaryRevision>()
            .Where(r => r.CompanyId == companyId && (r.Status == SalaryRevisionStatus.PendingHr || r.Status == SalaryRevisionStatus.PendingFinance))
            .Select(r => r.EmployeeId)
            .ToListAsync(cancellationToken)).ToHashSet();

    /// <inheritdoc />
    public async Task<int?> GetLastPaidPeriodAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PayrollRun>()
            .Where(r => r.CompanyId == companyId && (r.Status == PayrollStatus.Approved || r.Status == PayrollStatus.Disbursed))
            .Select(r => (int?)(r.PeriodYear * 12 + r.PeriodMonth - 1))
            .MaxAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmployeeSalaryAssignment>> GetAssignmentsOnAsync(int companyId, DateOnly date, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeSalaryAssignment>()
            .AsNoTracking()
            .Include(a => a.SalaryStructure)
            .Where(a => a.Employee.CompanyId == companyId && a.EffectiveFrom <= date && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value >= date))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Employee>> GetEmployeesAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>()
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.CompanyId == companyId
                        && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .ToListAsync(cancellationToken);
}
