using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Review cycles, appraisals and goals.</summary>
public class PerformanceRepository : GenericRepository<Appraisal>, IPerformanceRepository
{
    /// <summary>Initializes a new instance of the <see cref="PerformanceRepository"/> class.</summary>
    public PerformanceRepository(AppDbContext dbContext) : base(dbContext) { }

    private static CycleCounts Counts(IEnumerable<(AppraisalStatus Status, int Count)> rows)
    {
        int Of(AppraisalStatus s) => rows.Where(r => r.Status == s).Sum(r => r.Count);
        return new CycleCounts(rows.Sum(r => r.Count), Of(AppraisalStatus.PendingSelfReview), Of(AppraisalStatus.PendingManagerReview),
            Of(AppraisalStatus.ReadyToFinalize), Of(AppraisalStatus.Finalized));
    }

    /// <inheritdoc />
    public async Task AddCycleAsync(PerformanceCycle cycle, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PerformanceCycle>().AddAsync(cycle, cancellationToken);

    /// <inheritdoc />
    public async Task<PerformanceCycle?> GetCycleAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PerformanceCycle>().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<(PerformanceCycle Cycle, CycleCounts Counts)>> GetCyclesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var cycles = await _dbContext.Set<PerformanceCycle>().AsNoTracking()
            .Where(c => c.CompanyId == companyId)
            .OrderBy(c => c.Status).ThenByDescending(c => c.PeriodEnd).ThenByDescending(c => c.Id)
            .Take(200).ToListAsync(cancellationToken);
        var ids = cycles.Select(c => c.Id).ToList();
        var rows = await _dbContext.Set<Appraisal>().AsNoTracking()
            .Where(a => ids.Contains(a.CycleId))
            .GroupBy(a => new { a.CycleId, a.Status })
            .Select(g => new { g.Key.CycleId, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return cycles.Select(c => (c, Counts(rows.Where(r => r.CycleId == c.Id).Select(r => (r.Status, r.Count)).ToList()))).ToList();
    }

    /// <inheritdoc />
    public async Task<CycleCounts> CountCycleAsync(int cycleId, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<Appraisal>().AsNoTracking()
            .Where(a => a.CycleId == cycleId)
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return Counts(rows.Select(r => (r.Status, r.Count)).ToList());
    }

    /// <inheritdoc />
    public async Task<bool> CycleNameExistsAsync(int companyId, string name, int? exceptId, CancellationToken cancellationToken = default)
    {
        var n = name.Trim().ToLower();
        return await _dbContext.Set<PerformanceCycle>().AnyAsync(c => c.CompanyId == companyId && c.Name.ToLower() == n && c.Id != (exceptId ?? 0), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Appraisal?> GetAppraisalAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Appraisal>()
            .Include(a => a.Cycle)
            .Include(a => a.Employee)
            .Include(a => a.Reviewer)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appraisal>> GetCycleAppraisalsAsync(int cycleId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Appraisal>().AsNoTracking()
            .Include(a => a.Cycle)
            .Include(a => a.Employee)
            .Include(a => a.Reviewer)
            .Where(a => a.CycleId == cycleId)
            .OrderBy(a => a.Employee.FirstName).ThenBy(a => a.Employee.LastName).ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Appraisal> Items, int TotalCount)> GetAppraisalsPagedAsync(PerformanceScope scope, int? cycleId,
        AppraisalStatus? status, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Appraisal>().AsNoTracking().Where(a => a.CompanyId == scope.CompanyId);
        if (!scope.All)
        {
            var mgr = scope.ManagerEmployeeId ?? -1;
            q = q.Where(a => a.ReviewerEmployeeId == mgr);
        }
        if (cycleId.HasValue) q = q.Where(a => a.CycleId == cycleId.Value);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(a => (a.Employee.FirstName + " " + a.Employee.LastName).ToLower().Contains(term)
                || a.Employee.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q.Include(a => a.Cycle).Include(a => a.Employee).Include(a => a.Reviewer)
            .OrderBy(a => a.Status == AppraisalStatus.Finalized).ThenBy(a => a.Cycle.DueDate)
            .ThenBy(a => a.Employee.FirstName).ThenBy(a => a.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appraisal>> GetEmployeeAppraisalsAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Appraisal>().AsNoTracking()
            .Include(a => a.Cycle)
            .Include(a => a.Employee)
            .Include(a => a.Reviewer)
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.Cycle.PeriodEnd).ThenByDescending(a => a.Id)
            .Take(100).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<HashSet<int>> GetCycleEmployeeIdsAsync(int cycleId, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<Appraisal>().Where(a => a.CycleId == cycleId).Select(a => a.EmployeeId).ToListAsync(cancellationToken)).ToHashSet();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetEligibleEmployeesAsync(int companyId, DateOnly joinedBy, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => e.CompanyId == companyId && e.HireDate <= joinedBy
                && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddAppraisalsAsync(IEnumerable<Appraisal> appraisals, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Appraisal>().AddRangeAsync(appraisals, cancellationToken);

    /// <inheritdoc />
    public async Task AddGoalAsync(Goal goal, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Goal>().AddAsync(goal, cancellationToken);

    /// <inheritdoc />
    public async Task<Goal?> GetGoalAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Goal>().Include(g => g.Employee).FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    private static IQueryable<Goal> OpenFirst(IQueryable<Goal> q) =>
        q.OrderBy(g => g.Status).ThenBy(g => g.TargetDate).ThenBy(g => g.Id);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Goal>> GetEmployeeGoalsAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await OpenFirst(_dbContext.Set<Goal>().AsNoTracking().Include(g => g.Employee).Where(g => g.EmployeeId == employeeId))
            .Take(200).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetGoalsPagedAsync(PerformanceScope scope, int? employeeId, GoalStatus? status,
        string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Goal>().AsNoTracking().Where(g => g.CompanyId == scope.CompanyId);
        if (!scope.All)
        {
            var mgr = scope.ManagerEmployeeId ?? -1;
            q = q.Where(g => g.Employee.ManagerId == mgr);
        }
        if (employeeId.HasValue) q = q.Where(g => g.EmployeeId == employeeId.Value);
        if (status.HasValue) q = q.Where(g => g.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(g => g.Title.ToLower().Contains(term)
                || (g.Employee.FirstName + " " + g.Employee.LastName).ToLower().Contains(term)
                || g.Employee.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await OpenFirst(q.Include(g => g.Employee)).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }
}
