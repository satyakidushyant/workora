using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Which tasks a list covers.</summary>
/// <param name="CompanyId">Company.</param>
/// <param name="All">Every task of the company (HR).</param>
/// <param name="ManagerEmployeeId">Tasks of this manager's direct reports.</param>
/// <param name="CreatorUserUuid">Tasks this user created.</param>
public record TaskScope(int CompanyId, bool All, int? ManagerEmployeeId, Guid? CreatorUserUuid);

/// <summary>Filters for a task list.</summary>
public record TaskFilter(TaskItemStatus? Status, bool OpenOnly, TaskPriority? Priority, int? AssigneeEmployeeId, DateOnly? OverdueBefore, string? SearchTerm);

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
