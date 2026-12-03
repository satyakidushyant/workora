using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>A comment on a task, or a line of its activity.</summary>
public class TaskComment : TenantEntity
{
    /// <summary>The task.</summary>
    public int TaskItemId { get; private set; }

    /// <summary>Comment or activity.</summary>
    public TaskCommentKind Kind { get; private set; }

    /// <summary>Author's user id.</summary>
    public int? AuthorUserId { get; private set; }

    /// <summary>Author's name at the time.</summary>
    public string AuthorName { get; private set; } = string.Empty;

    /// <summary>Text.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>When it was written.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    private TaskComment() { }

    internal static TaskComment Create(int taskItemId, TaskCommentKind kind, int? authorUserId, string authorName, string body, DateTimeOffset at) => new()
    {
        TaskItemId = taskItemId,
        Kind = kind,
        AuthorUserId = authorUserId,
        AuthorName = authorName.Trim(),
        Body = body.Trim(),
        CreatedAt = at,
        IsActive = true
    };
}
