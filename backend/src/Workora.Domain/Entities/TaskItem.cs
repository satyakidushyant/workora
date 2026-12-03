using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Domain.Entities;

/// <summary>A piece of work given to an employee (or taken on by themselves), with its comment thread.</summary>
public class TaskItem : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Short title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Details.</summary>
    public string? Description { get; private set; }

    /// <summary>Who does the work.</summary>
    public int AssignedToEmployeeId { get; private set; }

    /// <summary>Who does the work.</summary>
    public Employee AssignedToEmployee { get; private set; } = null!;

    /// <summary>Employee who created it, when the creator is an employee.</summary>
    public int? CreatedByEmployeeId { get; private set; }

    /// <summary>Employee who created it.</summary>
    public Employee? CreatedByEmployee { get; private set; }

    /// <summary>Creator's name when the task was created (the creator may not be an employee).</summary>
    public string CreatedByName { get; private set; } = string.Empty;

    /// <summary>How urgent it is.</summary>
    public TaskPriority Priority { get; private set; }

    /// <summary>When it is due.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>Where it is.</summary>
    public TaskItemStatus Status { get; private set; }

    /// <summary>When it was marked done.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    private readonly List<TaskComment> _comments = new();

    /// <summary>Comments and activity, oldest first.</summary>
    public IReadOnlyCollection<TaskComment> Comments => _comments.AsReadOnly();

    private TaskItem() { }

    /// <summary>Creates a task in To do.</summary>
    public static TaskItem Create(int companyId, string title, string? description, int assignedToEmployeeId,
        int? createdByEmployeeId, string createdByName, TaskPriority priority, DateOnly dueDate)
    {
        var task = new TaskItem
        {
            CompanyId = companyId,
            AssignedToEmployeeId = assignedToEmployeeId,
            CreatedByEmployeeId = createdByEmployeeId,
            CreatedByName = createdByName.Trim(),
            Status = TaskItemStatus.ToDo
        };
        task.Edit(title, description, priority, dueDate);
        return task;
    }

    /// <summary>To do, in progress or in review.</summary>
    public bool IsOpen => Status is TaskItemStatus.ToDo or TaskItemStatus.InProgress or TaskItemStatus.InReview;

    /// <summary>The creator gave it to themselves; no review step.</summary>
    public bool IsSelfTask => CreatedByEmployeeId.HasValue && CreatedByEmployeeId == AssignedToEmployeeId;

    /// <summary>Open and past its due date.</summary>
    public bool IsOverdue(DateOnly today) => IsOpen && DueDate < today;

    private void RequireOpen()
    {
        if (!IsOpen) throw new DomainException("The task is closed.");
    }

    private void Move(TaskItemStatus from, TaskItemStatus to)
    {
        if (Status != from) throw new DomainException($"The task is not {Label(from)}.");
        Status = to;
    }

    /// <summary>Readable status.</summary>
    public static string Label(TaskItemStatus s) => s switch
    {
        TaskItemStatus.ToDo => "to do",
        TaskItemStatus.InProgress => "in progress",
        TaskItemStatus.InReview => "in review",
        TaskItemStatus.Completed => "done",
        _ => "cancelled"
    };

    /// <summary>Changes the details of an open task.</summary>
    public void Edit(string title, string? description, TaskPriority priority, DateOnly dueDate)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Task title is required.");
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Priority = priority;
        DueDate = dueDate;
    }

    /// <summary>Gives an open task to someone else; it starts again from To do.</summary>
    public void Reassign(int employeeId)
    {
        RequireOpen();
        AssignedToEmployeeId = employeeId;
        Status = TaskItemStatus.ToDo;
    }

    /// <summary>The assignee starts work.</summary>
    public void Start() => Move(TaskItemStatus.ToDo, TaskItemStatus.InProgress);

    /// <summary>The assignee puts it back to To do.</summary>
    public void Pause() => Move(TaskItemStatus.InProgress, TaskItemStatus.ToDo);

    /// <summary>The assignee hands it in for review.</summary>
    public void Submit()
    {
        if (Status is not (TaskItemStatus.ToDo or TaskItemStatus.InProgress)) throw new DomainException("Only work to do or in progress can be handed in.");
        Status = TaskItemStatus.InReview;
    }

    /// <summary>The reviewer sends it back for more work.</summary>
    public void SendBack() => Move(TaskItemStatus.InReview, TaskItemStatus.InProgress);

    /// <summary>Marks an open task done.</summary>
    public void Complete(DateTimeOffset at)
    {
        RequireOpen();
        Status = TaskItemStatus.Completed;
        CompletedAt = at;
    }

    /// <summary>Opens a done task again.</summary>
    public void Reopen()
    {
        if (Status != TaskItemStatus.Completed) throw new DomainException("Only a done task can be reopened.");
        Status = TaskItemStatus.InProgress;
        CompletedAt = null;
    }

    /// <summary>Drops an open task.</summary>
    public void Cancel()
    {
        RequireOpen();
        Status = TaskItemStatus.Cancelled;
    }

    /// <summary>Adds a comment or an activity line.</summary>
    public TaskComment AddComment(TaskCommentKind kind, int? authorUserId, string authorName, string body, DateTimeOffset at)
    {
        var comment = TaskComment.Create(Id, kind, authorUserId, authorName, body, at);
        _comments.Add(comment);
        return comment;
    }
}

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
