using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Repositories;

/// <summary>Resignations and exits.</summary>
public class EmployeeExitRepository : GenericRepository<EmployeeExit>, IEmployeeExitRepository
{
    /// <summary>Initializes a new instance of the repository.</summary>
    public EmployeeExitRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<EmployeeExit> WithDetails() =>
        _dbContext.Set<EmployeeExit>()
            .Include(x => x.Employee).ThenInclude(e => e.Department)
            .Include(x => x.Items);

    /// <inheritdoc />
    public async Task<List<EmployeeExit>> GetForCompanyAsync(int companyId, ExitStatus? status, CancellationToken cancellationToken = default) =>
        await WithDetails()
            .Where(x => x.CompanyId == companyId && (status == null || x.Status == status))
            .OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id)
            .Take(ExitLimits.MaxListed)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<EmployeeExit?> GetInCompanyAsync(int companyId, int id, CancellationToken cancellationToken = default) =>
        WithDetails().FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<EmployeeExit?> GetLatestForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        WithDetails().Where(x => x.EmployeeId == employeeId).OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> HasOpenAsync(int employeeId, CancellationToken cancellationToken = default) =>
        _dbContext.Set<EmployeeExit>().AnyAsync(x => x.EmployeeId == employeeId
            && (x.Status == ExitStatus.Submitted || x.Status == ExitStatus.InClearance), cancellationToken);

    /// <inheritdoc />
    public async Task<List<AssetAssignment>> GetAssetsOutAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default) =>
        employeeIds.Count == 0 ? new List<AssetAssignment>() :
        await _dbContext.Set<AssetAssignment>().AsNoTracking()
            .Include(a => a.Asset)
            .Where(a => employeeIds.Contains(a.EmployeeId) && a.ReturnedDate == null)
            .OrderBy(a => a.AssignedDate)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Employee>> GetCurrentEmployeesAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.CompanyId == companyId
                        && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .ToListAsync(cancellationToken);
}
