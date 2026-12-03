using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks;

/// <summary>Team tasks: the company's for HR, direct reports' and those the caller assigned for others.</summary>
public record GetTeamTasksQuery : PagedQueryBase, IRequest<ApiResponse<TaskPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>One status.</summary>
    public TaskItemStatus? Status { get; init; }

    /// <summary>Only to do, in progress and in review (ignored when Status is set).</summary>
    public bool OpenOnly { get; init; }

    /// <summary>Only open tasks past their due date.</summary>
    public bool OverdueOnly { get; init; }

    /// <summary>One priority.</summary>
    public TaskPriority? Priority { get; init; }

    /// <summary>One assignee.</summary>
    public int? AssigneeId { get; init; }
}

/// <summary>Which of the caller's tasks.</summary>
public enum MyTasksView
{
    /// <summary>Given to me (my own included).</summary>
    Assigned = 1,

    /// <summary>I gave to other people.</summary>
    Created = 2
}

/// <summary>The caller's tasks.</summary>
public record GetMyTasksQuery(MyTasksView View) : IRequest<ApiResponse<IReadOnlyList<TaskDto>>>;

/// <summary>A task with its comments.</summary>
public record GetTaskQuery(int Id) : IRequest<ApiResponse<TaskDetailDto>>;

/// <summary>Details of a task as entered.</summary>
public abstract record TaskFields
{
    /// <summary>Title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Details.</summary>
    public string? Description { get; init; }

    /// <summary>Priority.</summary>
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;

    /// <summary>Due date.</summary>
    public DateOnly DueDate { get; init; }

    /// <summary>Who does it; empty for the caller.</summary>
    public int? AssigneeId { get; init; }
}

/// <summary>Creates a task.</summary>
public record CreateTaskCommand : TaskFields, IRequest<ApiResponse<TaskDetailDto>>;

/// <summary>Changes an open task (and maybe its assignee).</summary>
public record UpdateTaskCommand : TaskFields, IRequest<ApiResponse<TaskDetailDto>>
{
    /// <summary>The task (from the route).</summary>
    public int Id { get; init; }
}

/// <summary>A move on a task.</summary>
public enum TaskMove
{
    /// <summary>To do → in progress.</summary>
    Start = 1,

    /// <summary>In progress → to do.</summary>
    Pause = 2,

    /// <summary>Hand in for review.</summary>
    Submit = 3,

    /// <summary>Mark done.</summary>
    Complete = 4,

    /// <summary>Review → in progress (with a reason).</summary>
    SendBack = 5,

    /// <summary>Done → in progress.</summary>
    Reopen = 6,

    /// <summary>Drop it.</summary>
    Cancel = 7
}

/// <summary>Moves a task, with an optional comment (required when sending back).</summary>
public record MoveTaskCommand(int Id, TaskMove Move, string? Comment) : IRequest<ApiResponse<TaskDetailDto>>;

/// <summary>Body of the move endpoints.</summary>
public record MoveTaskRequest(string? Comment);

/// <summary>Adds a comment.</summary>
public record AddTaskCommentCommand(int Id, string Body) : IRequest<ApiResponse<TaskDetailDto>>;

/// <summary>Body of the comment endpoint.</summary>
public record AddTaskCommentRequest(string Body);

/// <summary>Shared rules for create and update.</summary>
public abstract class TaskFieldsValidator<T> : AbstractValidator<T> where T : TaskFields
{
    /// <summary>Initializes the rules.</summary>
    protected TaskFieldsValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Enter a title.").MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.DueDate).NotEmpty().WithMessage("Enter the due date.");
    }
}

/// <summary>Validates <see cref="CreateTaskCommand"/>.</summary>
public class CreateTaskCommandValidator : TaskFieldsValidator<CreateTaskCommand> { }

/// <summary>Validates <see cref="UpdateTaskCommand"/>.</summary>
public class UpdateTaskCommandValidator : TaskFieldsValidator<UpdateTaskCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateTaskCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}

/// <summary>Validates <see cref="MoveTaskCommand"/>.</summary>
public class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    /// <summary>Initializes the rules.</summary>
    public MoveTaskCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Comment).NotEmpty().When(x => x.Move == TaskMove.SendBack).WithMessage("Say what still needs doing.");
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}

/// <summary>Validates <see cref="AddTaskCommentCommand"/>.</summary>
public class AddTaskCommentCommandValidator : AbstractValidator<AddTaskCommentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddTaskCommentCommandValidator() => RuleFor(x => x.Body).NotEmpty().WithMessage("Write a comment.").MaximumLength(2000);
}
