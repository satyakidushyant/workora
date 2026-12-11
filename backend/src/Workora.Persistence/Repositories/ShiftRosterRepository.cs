using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IShiftRosterRepository"/>
public class ShiftRosterRepository : GenericRepository<ShiftRoster>, IShiftRosterRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftRosterRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public ShiftRosterRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<ShiftRoster>> ListAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<ShiftRoster>().Include(r => r.Days).ThenInclude(d => d.Shift)
            .Where(r => r.CompanyId == companyId).OrderBy(r => r.Name).AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<ShiftRoster?> GetAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<ShiftRoster>().Include(r => r.Days).ThenInclude(d => d.Shift).AsNoTracking()
            .FirstOrDefaultAsync(r => r.Uuid == uuid && r.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<ShiftRoster?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<ShiftRoster>().Include(r => r.Days)
            .FirstOrDefaultAsync(r => r.Uuid == uuid && r.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default)
    {
        var lower = name.Trim().ToLower();
        return await _dbContext.Set<ShiftRoster>()
            .AnyAsync(r => r.CompanyId == companyId && r.Name.ToLower() == lower && (excludeId == null || r.Id != excludeId), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, int>> CountPeopleAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>()
            .Where(e => e.CompanyId == companyId && e.IsActive && (e.EndDate == null || e.EndDate >= today))
            .GroupBy(e => e.ShiftRosterId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> EverUsedAsync(int shiftRosterId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>().AnyAsync(e => e.ShiftRosterId == shiftRosterId && e.IsActive, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> InUseAsync(int shiftRosterId, DateOnly today, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>()
            .AnyAsync(e => e.ShiftRosterId == shiftRosterId && e.IsActive && (e.EndDate == null || e.EndDate >= today), cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmployeeRoster>> GetPeopleAsync(int shiftRosterId, DateOnly today, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>().Include(e => e.Employee).ThenInclude(x => x.Department)
            .Where(e => e.ShiftRosterId == shiftRosterId && e.IsActive && (e.EndDate == null || e.EndDate >= today))
            .OrderBy(e => e.Employee.FirstName).ThenBy(e => e.Employee.LastName).ThenBy(e => e.StartDate)
            .AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<EmployeeRoster?> GetEmployeeRosterAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>()
            .Include(e => e.Employee).ThenInclude(x => x.Department)
            .Include(e => e.ShiftRoster).ThenInclude(r => r.Days)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmployeeRoster>> GetRunningFromAsync(int employeeId, DateOnly from, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>()
            .Where(e => e.EmployeeId == employeeId && e.IsActive && (e.EndDate == null || e.EndDate >= from))
            .OrderBy(e => e.StartDate)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmployeeRoster>> GetDueForFillAsync(DateOnly today, DateOnly until, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>().Include(e => e.ShiftRoster).ThenInclude(r => r.Days)
            .Where(e => e.IsActive && e.FilledUntil < until && (e.EndDate == null || e.EndDate >= today))
            .OrderBy(e => e.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmployeeRoster>> GetOverlappingAsync(int companyId, IReadOnlyCollection<int> employeeIds, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>().Include(e => e.ShiftRoster).ThenInclude(r => r.Days)
            .Where(e => e.CompanyId == companyId && employeeIds.Contains(e.EmployeeId) && e.IsActive && e.StartDate <= to
                        && (e.EndDate == null || e.EndDate >= from))
            .AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddEmployeeRosterAsync(EmployeeRoster employeeRoster, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmployeeRoster>().AddAsync(employeeRoster, cancellationToken);

    /// <inheritdoc />
    public async Task<List<Employee>> GetEmployeesAsync(int companyId, IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().Where(e => e.CompanyId == companyId && employeeIds.Contains(e.Id))
            .AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<Employee>> GetCurrentEmployeesAsync(int companyId, int? departmentId, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Employee>().Include(e => e.Department)
            .Where(e => e.CompanyId == companyId && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);
        if (departmentId.HasValue)
        {
            query = query.Where(e => e.DepartmentId == departmentId.Value);
        }

        return await query.OrderBy(e => e.FirstName).ThenBy(e => e.LastName).AsNoTracking().ToListAsync(cancellationToken);
    }
}
