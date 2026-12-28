using Workora.Application.Features.Performance.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>A goal.</summary>
public record GoalDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string Title,
    string? Description,
    DateOnly TargetDate,
    bool IsOverdue,
    int Progress,
    GoalStatus Status,
    string? ProgressNote,
    DateTimeOffset? ProgressUpdatedAt,
    DateTimeOffset? CompletedAt,
    string SetByName,
    DateTimeOffset CreatedAt,
    bool IsMine,
    GoalActionsDto Actions)
{
    /// <summary>Maps a goal loaded with its employee.</summary>
    public static GoalDto From(Goal g, PerformanceActor actor, DateOnly today) => new(
        g.Uuid, g.Employee?.Uuid ?? Guid.Empty, g.Employee?.EmployeeCode ?? string.Empty,
        g.Employee != null ? $"{g.Employee.FirstName} {g.Employee.LastName}".Trim() : string.Empty,
        g.Title, g.Description, g.TargetDate, g.Status == GoalStatus.InProgress && g.TargetDate < today,
        g.ProgressPercentage, g.Status, g.ProgressNote, g.ProgressUpdatedAt, g.CompletedAt, g.SetByName, g.CreatedAt,
        actor.OwnsGoal(g), actor.Actions(g));
}
