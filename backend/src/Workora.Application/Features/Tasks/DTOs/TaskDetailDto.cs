using Workora.Application.Features.Tasks.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>A task with its comments, oldest first.</summary>
public record TaskDetailDto(TaskDto Task, IReadOnlyList<TaskCommentDto> Comments)
{
    /// <summary>Maps a task loaded with its comments.</summary>
    public static TaskDetailDto From(TaskItem t, TaskActor actor, DateOnly today) => new(TaskDto.From(t, actor, today),
        t.Comments.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new TaskCommentDto(c.Uuid, c.Kind, c.AuthorName, c.Body, c.CreatedAt, c.AuthorUserId == actor.UserId && actor.UserId != 0))
            .ToList());
}
