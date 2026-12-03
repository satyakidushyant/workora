using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for salary structures and employee salary mappings.
/// </summary>
public class SalaryStructureRepository : GenericRepository<SalaryStructure>, ISalaryStructureRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SalaryStructureRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public SalaryStructureRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SalaryStructure>> GetByCompanyIdAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<SalaryStructure>()
            .AsNoTracking()
            .Include(s => s.Components)
            .Where(s => s.CompanyId == companyId)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SalaryStructure?> GetWithComponentsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<SalaryStructure>()
            .Include(s => s.Components)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EmployeeSalaryAssignment?> GetActiveEmployeeAssignmentAsync(int employeeId, DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return await _dbContext.Set<EmployeeSalaryAssignment>()
            .Include(a => a.SalaryStructure)
            .ThenInclude(s => s.Components)
            .Where(a => a.EmployeeId == employeeId &&
                        a.EffectiveFrom <= targetDate &&
                        (!a.EffectiveTo.HasValue || a.EffectiveTo.Value >= targetDate))
            .OrderByDescending(a => a.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AssignStructureAsync(EmployeeSalaryAssignment assignment, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<EmployeeSalaryAssignment>().AddAsync(assignment, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmployeeSalaryAssignment>> GetAssignmentHistoryAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<EmployeeSalaryAssignment>()
            .AsNoTracking()
            .Include(a => a.SalaryStructure)
            .ThenInclude(s => s.Components)
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.EffectiveFrom)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasAssignmentStartingFromAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        return _dbContext.Set<EmployeeSalaryAssignment>()
            .AnyAsync(a => a.EmployeeId == employeeId && a.EffectiveFrom >= date, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> IsNameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return _dbContext.Set<SalaryStructure>()
            .AnyAsync(s => s.CompanyId == companyId && s.Name.ToLower() == normalized &&
                           (!excludeId.HasValue || s.Id != excludeId.Value), cancellationToken);
    }
}
