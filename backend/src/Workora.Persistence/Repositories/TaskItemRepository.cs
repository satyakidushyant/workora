using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="ITaskItemRepository"/>.</summary>
public class TaskItemRepository : GenericRepository<TaskItem>, ITaskItemRepository
{
    /// <summary>Initializes a new instance of the <see cref="TaskItemRepository"/> class.</summary>
    public TaskItemRepository(AppDbContext dbContext) : base(dbContext) { }

    private static IQueryable<TaskItem> OpenFirst(IQueryable<TaskItem> q) =>
        q.OrderBy(t => t.Status == TaskItemStatus.Completed || t.Status == TaskItemStatus.Cancelled)
         .ThenBy(t => t.DueDate).ThenByDescending(t => t.Priority).ThenBy(t => t.Id);

    /// <inheritdoc />
    public async Task<TaskItem?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<TaskItem>()
            .Include(t => t.AssignedToEmployee)
            .Include(t => t.CreatedByEmployee)
            .Include(t => t.Comments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskItem>> GetAssignedToAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await OpenFirst(_dbContext.Set<TaskItem>().AsNoTracking()
            .Include(t => t.AssignedToEmployee)
            .Include(t => t.CreatedByEmployee)
            .Where(t => t.AssignedToEmployeeId == employeeId))
            .Take(500).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskItem>> GetCreatedByAsync(Guid userUuid, int? exceptAssigneeId, CancellationToken cancellationToken = default) =>
        await OpenFirst(_dbContext.Set<TaskItem>().AsNoTracking()
            .Include(t => t.AssignedToEmployee)
            .Include(t => t.CreatedByEmployee)
            .Where(t => t.CreatedBy == userUuid && t.AssignedToEmployeeId != (exceptAssigneeId ?? 0)))
            .Take(500).ToListAsync(cancellationToken);

    private IQueryable<TaskItem> Scoped(TaskScope scope)
    {
        var q = _dbContext.Set<TaskItem>().AsNoTracking().Where(t => t.CompanyId == scope.CompanyId);
        if (!scope.All)
        {
            var mgr = scope.ManagerEmployeeId ?? -1;
            var uuid = scope.CreatorUserUuid ?? Guid.Empty;
            q = q.Where(t => t.AssignedToEmployee.ManagerId == mgr || (t.CreatedBy == uuid && t.AssignedToEmployeeId != mgr));
        }
        return q;
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(TaskScope scope, TaskFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = Scoped(scope);
        if (filter.Status.HasValue)
            q = q.Where(t => t.Status == filter.Status.Value);
        else if (filter.OpenOnly)
            q = q.Where(t => t.Status == TaskItemStatus.ToDo || t.Status == TaskItemStatus.InProgress || t.Status == TaskItemStatus.InReview);
        if (filter.Priority.HasValue)
            q = q.Where(t => t.Priority == filter.Priority.Value);
        if (filter.AssigneeEmployeeId.HasValue)
            q = q.Where(t => t.AssignedToEmployeeId == filter.AssigneeEmployeeId.Value);
        if (filter.OverdueBefore.HasValue)
        {
            var day = filter.OverdueBefore.Value;
            q = q.Where(t => t.DueDate < day && (t.Status == TaskItemStatus.ToDo || t.Status == TaskItemStatus.InProgress || t.Status == TaskItemStatus.InReview));
        }
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            q = q.Where(t => t.Title.ToLower().Contains(term)
                || (t.AssignedToEmployee.FirstName + " " + t.AssignedToEmployee.LastName).ToLower().Contains(term)
                || t.AssignedToEmployee.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await OpenFirst(q.Include(t => t.AssignedToEmployee).Include(t => t.CreatedByEmployee))
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(int Open, int InReview, int Overdue)> CountAsync(TaskScope scope, DateOnly today, CancellationToken cancellationToken = default)
    {
        var open = Scoped(scope).Where(t => t.Status == TaskItemStatus.ToDo || t.Status == TaskItemStatus.InProgress || t.Status == TaskItemStatus.InReview);
        return (await open.CountAsync(cancellationToken),
            await open.CountAsync(t => t.Status == TaskItemStatus.InReview, cancellationToken),
            await open.CountAsync(t => t.DueDate < today, cancellationToken));
    }
}
