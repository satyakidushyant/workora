using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Tasks and their comments.</summary>
public interface ITaskItemRepository : IRepository<TaskItem>
{
    /// <summary>The task with its people and comments (tracked).</summary>
    Task<TaskItem?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Tasks given to an employee, open first.</summary>
    Task<IReadOnlyList<TaskItem>> GetAssignedToAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Tasks a user gave to other people, open first.</summary>
    Task<IReadOnlyList<TaskItem>> GetCreatedByAsync(Guid userUuid, int? exceptAssigneeId, CancellationToken cancellationToken = default);

    /// <summary>A page of tasks in scope.</summary>
    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(TaskScope scope, TaskFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Open, in-review and overdue counts in scope.</summary>
    Task<(int Open, int InReview, int Overdue)> CountAsync(TaskScope scope, DateOnly today, CancellationToken cancellationToken = default);
}
