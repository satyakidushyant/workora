using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Tasks;

/// <summary>A task in a list.</summary>
public record TaskDto(
    int Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    TaskItemStatus Status,
    DateOnly DueDate,
    bool IsOverdue,
    int AssigneeId,
    string AssigneeCode,
    string AssigneeName,
    int? CreatedByEmployeeId,
    string CreatedByName,
    bool IsSelfTask,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    TaskActionsDto Actions)
{
    /// <summary>Maps a task loaded with its assignee.</summary>
    public static TaskDto From(TaskItem t, TaskActor actor, DateOnly today) => new(
        t.Id, t.Title, t.Description, t.Priority, t.Status, t.DueDate, t.IsOverdue(today),
        t.AssignedToEmployeeId, t.AssignedToEmployee?.EmployeeCode ?? string.Empty,
        t.AssignedToEmployee != null ? $"{t.AssignedToEmployee.FirstName} {t.AssignedToEmployee.LastName}".Trim() : string.Empty,
        t.CreatedByEmployeeId, t.CreatedByName, t.IsSelfTask, t.CreatedAt, t.CompletedAt, actor.Actions(t));
}

/// <summary>A comment or activity line.</summary>
public record TaskCommentDto(int Id, TaskCommentKind Kind, string AuthorName, string Body, DateTimeOffset CreatedAt, bool IsMine);

/// <summary>A task with its comments, oldest first.</summary>
public record TaskDetailDto(TaskDto Task, IReadOnlyList<TaskCommentDto> Comments)
{
    /// <summary>Maps a task loaded with its comments.</summary>
    public static TaskDetailDto From(TaskItem t, TaskActor actor, DateOnly today) => new(TaskDto.From(t, actor, today),
        t.Comments.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new TaskCommentDto(c.Id, c.Kind, c.AuthorName, c.Body, c.CreatedAt, c.AuthorUserId == actor.UserId && actor.UserId != 0))
            .ToList());
}

/// <summary>Open, in-review and overdue counts.</summary>
public record TaskCountsDto(int Open, int InReview, int Overdue);

/// <summary>A page of tasks with counts.</summary>
public record TaskPageDto(IReadOnlyList<TaskDto> Items, int TotalCount, int PageNumber, int PageSize, TaskCountsDto Counts);
