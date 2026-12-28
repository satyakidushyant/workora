using Workora.Application.Features.Tasks.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>A task in a list.</summary>
public record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    TaskItemStatus Status,
    DateOnly DueDate,
    bool IsOverdue,
    Guid AssigneeId,
    string AssigneeCode,
    string AssigneeName,
    Guid? CreatedByEmployeeId,
    string CreatedByName,
    bool IsSelfTask,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    TaskActionsDto Actions)
{
    /// <summary>Maps a task loaded with its assignee.</summary>
    public static TaskDto From(TaskItem t, TaskActor actor, DateOnly today) => new(
        t.Uuid, t.Title, t.Description, t.Priority, t.Status, t.DueDate, t.IsOverdue(today),
        t.AssignedToEmployee?.Uuid ?? Guid.Empty, t.AssignedToEmployee?.EmployeeCode ?? string.Empty,
        t.AssignedToEmployee != null ? $"{t.AssignedToEmployee.FirstName} {t.AssignedToEmployee.LastName}".Trim() : string.Empty,
        t.CreatedByEmployee?.Uuid, t.CreatedByName, t.IsSelfTask, t.CreatedAt, t.CompletedAt, actor.Actions(t));
}
