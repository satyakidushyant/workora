namespace Workora.Domain.Enums;

/// <summary>What a task comment is.</summary>
public enum TaskCommentKind
{
    /// <summary>Written by a person.</summary>
    Comment = 1,

    /// <summary>Recorded when the task changed (moved, reassigned, edited).</summary>
    Activity = 2
}
