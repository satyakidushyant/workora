using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads the organization chart with no tracking; the tenant filter and row-level security keep it to the caller's tenant.</summary>
public class OrgChartReader : IOrgChartReader
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="OrgChartReader"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public OrgChartReader(AppDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<IReadOnlyList<OrgChartCompanyRow>> CompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Company>().AsNoTracking()
            .Where(c => companyIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new OrgChartCompanyRow(c.Id, c.Uuid, c.Name))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OrgChartPersonRow>> PeopleAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => companyIds.Contains(e.CompanyId) && e.IsActive
                && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated)
            .Select(e => new OrgChartPersonRow(e.Id, e.CompanyId, e.EmployeeCode, e.FirstName, e.LastName, e.Designation.Title,
                e.DepartmentId, e.ManagerId, e.Branch.Name, e.Company.Uuid, e.Department.Uuid, e.Uuid))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OrgChartDepartmentRow>> DepartmentsAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Department>().AsNoTracking()
            .Where(d => companyIds.Contains(d.CompanyId) && d.IsActive)
            .Select(d => new OrgChartDepartmentRow(d.Id, d.CompanyId, d.Code, d.Name, d.ParentDepartmentId, d.HeadEmployeeId, d.Uuid, d.Company.Uuid))
            .ToListAsync(cancellationToken);
}
