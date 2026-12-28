using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Tasks.Commands;
using Workora.Application.Features.Tasks.Common;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Handlers;

/// <summary>Handler for the task commands.</summary>
public class TaskCommandHandlers :
    IRequestHandler<CreateTaskCommand, ApiResponse<TaskDetailDto>>,
    IRequestHandler<UpdateTaskCommand, ApiResponse<TaskDetailDto>>,
    IRequestHandler<MoveTaskCommand, ApiResponse<TaskDetailDto>>,
    IRequestHandler<AddTaskCommentCommand, ApiResponse<TaskDetailDto>>
{
    private readonly ITaskItemRepository _tasks;
    private readonly IEmployeeRepository _employees;
    private readonly ITaskActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TaskCommandHandlers(ITaskItemRepository tasks, IEmployeeRepository employees, ITaskActorResolver actors,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant, INotifier notifier, IEntityIdResolver ids)
    {
        _ids = ids;
        _tenant = tenant;
        _tasks = tasks;
        _employees = employees;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<TaskDetailDto> FieldFail(string field, string message) =>
        ApiResponse<TaskDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private static ApiResponse<TaskDetailDto> NotAllowed() => ApiResponse<TaskDetailDto>.Fail(TaskMessages.ActionNotAllowed);

    private static string NameOf(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    /// <summary>The employee the task goes to, checked against what the actor may do.</summary>
    private async Task<(Employee? Employee, ApiResponse<TaskDetailDto>? Error)> AssigneeAsync(TaskActor actor, int? assigneeId, int? companyId, CancellationToken cancellationToken)
    {
        var id = assigneeId ?? actor.EmployeeId;
        if (id == null)
            return (null, FieldFail("assigneeId", TaskMessages.ChooseWhoDoesIt));
        var employee = await _employees.GetByIdAsync(id.Value, cancellationToken);
        if (employee == null || (companyId.HasValue && employee.CompanyId != companyId))
            return (null, FieldFail("assigneeId", TaskMessages.ChooseEmployeeOfThisCompany));
        if (employee.TerminationDate.HasValue && employee.TerminationDate.Value < Today)
            return (null, FieldFail("assigneeId", TaskMessages.ThatEmployeeHasLeft));
        if (!actor.MayAssignTo(employee))
            return (null, FieldFail("assigneeId", TaskMessages.YouCanGiveTasksOnlyTo));
        return (employee, null);
    }

    private async Task<ApiResponse<TaskDetailDto>> SavedAsync(TaskItem task, TaskActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _tasks.GetDetailAsync(task.Id, cancellationToken);
        return ApiResponse<TaskDetailDto>.Success(TaskDetailDto.From(saved!, actor, Today), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (request.DueDate < Today)
            return FieldFail("dueDate", TaskMessages.DueDateCannotBeInPast);
        var (employee, error) = await AssigneeAsync(actor, await _ids.FilterIdAsync<Employee>(request.AssigneeId, cancellationToken), _tenant.ResolveCompanyId() ?? -1, cancellationToken);
        if (employee == null) return error!;

        var task = TaskItem.Create(employee.CompanyId, request.Title, request.Description, employee.Id, actor.EmployeeId,
            actor.Name, request.Priority, request.DueDate);
        task.CreatedBy = actor.UserUuid; // the DbContext stamps only times, so record who gave the task here
        await _tasks.AddAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        task.AddComment(TaskCommentKind.Activity, actor.UserId, actor.Name,
            employee.Id == actor.EmployeeId ? TaskMessages.CreatedTask : string.Format(TaskMessages.CreatedTaskForFormat, NameOf(employee)), _clock.UtcNow);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(employee.Id),
            NotificationTexts.TaskAssigned(actor.Name, task.Title, task.DueDate, task.Uuid), cancellationToken);
        return await SavedAsync(task, actor, TaskMessages.Created, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(await _ids.IdOrNoMatchAsync<TaskItem>(request.Id, cancellationToken), cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(TaskMessages.NotFound);
        if (!actor.Actions(task).Edit)
            return NotAllowed();
        if (request.DueDate != task.DueDate && request.DueDate < Today)
            return FieldFail("dueDate", TaskMessages.DueDateCannotBeInPast);

        var changes = new List<string>();
        var newAssignee = await _ids.FilterIdAsync<Employee>(request.AssigneeId, cancellationToken) ?? task.AssignedToEmployeeId;
        if (newAssignee != task.AssignedToEmployeeId)
        {
            if (task.IsSelfTask && !actor.IsOwner(task))
                return FieldFail("assigneeId", TaskMessages.YouCanGiveTasksOnlyTo);
            var (employee, error) = await AssigneeAsync(actor, newAssignee, task.CompanyId, cancellationToken);
            if (employee == null) return error!;
            task.Reassign(employee.Id);
            changes.Add($"gave it to {NameOf(employee)}");
            await _notifier.NotifyAsync(NotificationRecipients.Employees(employee.Id),
                NotificationTexts.TaskAssigned(actor.Name, request.Title.Trim(), request.DueDate, task.Uuid), cancellationToken);
        }

        if (request.DueDate != task.DueDate) changes.Add($"moved the due date to {request.DueDate:dd MMM yyyy}");
        if (request.Priority != task.Priority) changes.Add($"set the priority to {request.Priority}");
        if (request.Title.Trim() != task.Title || (request.Description ?? string.Empty).Trim() != (task.Description ?? string.Empty)) changes.Add("edited the details");
        task.Edit(request.Title, request.Description, request.Priority, request.DueDate);
        if (changes.Count > 0)
        {
            var text = string.Join(", ", changes);
            task.AddComment(TaskCommentKind.Activity, actor.UserId, actor.Name, char.ToUpperInvariant(text[0]) + text[1..] + ".", _clock.UtcNow);
        }

        return await SavedAsync(task, actor, TaskMessages.Updated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(MoveTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(await _ids.IdOrNoMatchAsync<TaskItem>(request.Id, cancellationToken), cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(TaskMessages.NotFound);

        var can = actor.Actions(task);
        var (allowed, apply, line) = request.Move switch
        {
            TaskMove.Start => (can.Start, (Action)task.Start, TaskMessages.StartedWork),
            TaskMove.Pause => (can.Pause, task.Pause, TaskMessages.MovedItBackToToDo),
            TaskMove.Submit => (can.Submit, task.Submit, TaskMessages.HandedItInForReview),
            TaskMove.Complete => (can.Complete, () => task.Complete(_clock.UtcNow), TaskMessages.MarkedItDone),
            TaskMove.SendBack => (can.SendBack, task.SendBack, TaskMessages.SentItBack),
            TaskMove.Reopen => (can.Reopen, task.Reopen, TaskMessages.ReopenedIt),
            _ => (can.Cancel, task.Cancel, TaskMessages.CancelledIt)
        };
        if (!allowed)
            return NotAllowed();

        apply();
        task.AddComment(TaskCommentKind.Activity, actor.UserId, actor.Name, line, _clock.UtcNow);
        if (!string.IsNullOrWhiteSpace(request.Comment))
            task.AddComment(TaskCommentKind.Comment, actor.UserId, actor.Name, request.Comment, _clock.UtcNow);
        return await SavedAsync(task, actor, TaskMessages.StatusUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(AddTaskCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(await _ids.IdOrNoMatchAsync<TaskItem>(request.Id, cancellationToken), cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(TaskMessages.NotFound);

        task.AddComment(TaskCommentKind.Comment, actor.UserId, actor.Name, request.Body, _clock.UtcNow);
        return await SavedAsync(task, actor, TaskMessages.CommentAdded, cancellationToken);
    }
}
