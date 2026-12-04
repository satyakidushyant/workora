using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for training programs and their enrolments.
/// </summary>
public class TrainingRepository : GenericRepository<TrainingProgram>, ITrainingRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TrainingRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public TrainingRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<TrainingProgram> WithEnrollments(bool tracked) =>
        (tracked ? _dbContext.Set<TrainingProgram>() : _dbContext.Set<TrainingProgram>().AsNoTracking())
            .Include(p => p.Enrollments).ThenInclude(e => e.Employee).ThenInclude(e => e.Department)
            .AsSplitQuery();

    /// <inheritdoc />
    public async Task<TrainingProgram?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await WithEnrollments(true).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<int?> GetProgramIdOfEnrollmentAsync(int enrollmentId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<TrainingEnrollment>().AsNoTracking()
            .Where(e => e.Id == enrollmentId).Select(e => (int?)e.TrainingProgramId)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<TrainingProgram> Items, int TotalCount)> GetPagedAsync(int companyId, bool includeDrafts, TrainingProgramStatus? status, TrainingCategory? category,
        bool upcomingOnly, string? searchTerm, DateOnly today, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<TrainingProgram>().AsNoTracking().Where(p => p.CompanyId == companyId);
        if (!includeDrafts) q = q.Where(p => p.Status != TrainingProgramStatus.Draft);
        if (status.HasValue) q = q.Where(p => p.Status == status.Value);
        if (category.HasValue) q = q.Where(p => p.Category == category.Value);
        if (upcomingOnly) q = q.Where(p => (p.Status == TrainingProgramStatus.Draft || p.Status == TrainingProgramStatus.Open) && p.EndDate >= today);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(p => p.Title.ToLower().Contains(term) || p.TrainerName.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .Include(p => p.Enrollments)
            .AsSplitQuery()
            .OrderBy(p => p.Status == TrainingProgramStatus.Open || p.Status == TrainingProgramStatus.Draft ? 0 : 1)
            .ThenBy(p => p.Status == TrainingProgramStatus.Open || p.Status == TrainingProgramStatus.Draft ? p.StartDate : DateOnly.MaxValue)
            .ThenByDescending(p => p.StartDate)
            .ThenByDescending(p => p.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(int Upcoming, int Running, int Drafts, int CompletedSince)> CountAsync(int companyId, DateOnly today, DateOnly since, CancellationToken cancellationToken = default)
    {
        var programs = _dbContext.Set<TrainingProgram>().AsNoTracking().Where(p => p.CompanyId == companyId);
        var open = programs.Where(p => p.Status == TrainingProgramStatus.Open);
        var upcoming = await open.CountAsync(p => p.StartDate > today, cancellationToken);
        var running = await open.CountAsync(p => p.StartDate <= today && p.EndDate >= today, cancellationToken);
        var drafts = await programs.CountAsync(p => p.Status == TrainingProgramStatus.Draft, cancellationToken);
        var completed = await programs.CountAsync(p => p.Status == TrainingProgramStatus.Completed && p.EndDate >= since, cancellationToken);
        return (upcoming, running, drafts, completed);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrainingProgram>> GetSignUpsAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<TrainingProgram>().AsNoTracking()
            .Where(p => p.CompanyId == companyId && p.Status == TrainingProgramStatus.Open && p.AllowSelfEnrol && p.StartDate > today)
            .Include(p => p.Enrollments)
            .AsSplitQuery()
            .OrderBy(p => p.StartDate).ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrainingProgram>> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await WithEnrollments(false)
            .Where(p => p.Enrollments.Any(e => e.EmployeeId == employeeId))
            .OrderByDescending(p => p.StartDate).ThenByDescending(p => p.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetEligibleEmployeeIdsAsync(int companyId, IReadOnlyCollection<int> employeeIds, int? departmentId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => e.CompanyId == companyId
                && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated
                && (employeeIds.Contains(e.Id) || (departmentId.HasValue && e.DepartmentId == departmentId.Value)))
            .OrderBy(e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetNomineesAsync(int companyId, IReadOnlyCollection<int>? onlyIds, string? searchTerm, int take, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => e.CompanyId == companyId
                && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);
        if (onlyIds != null) q = q.Where(e => onlyIds.Contains(e.Id));
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(e => (e.FirstName + " " + e.LastName).ToLower().Contains(term) || e.EmployeeCode.ToLower().Contains(term));
        }

        return await q.Include(e => e.Department)
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ThenBy(e => e.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
