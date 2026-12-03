using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks;

/// <summary>Handler for the task queries.</summary>
public class TaskQueryHandlers :
    IRequestHandler<GetTeamTasksQuery, ApiResponse<TaskPageDto>>,
    IRequestHandler<GetMyTasksQuery, ApiResponse<IReadOnlyList<TaskDto>>>,
    IRequestHandler<GetTaskQuery, ApiResponse<TaskDetailDto>>
{
    private readonly ITaskItemRepository _tasks;
    private readonly ITaskActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TaskQueryHandlers(ITaskItemRepository tasks, ITaskActorResolver actors, ITenantContext tenant, IDateTimeProvider clock)
    {
        _tasks = tasks;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    /// <inheritdoc />
    public async Task<ApiResponse<TaskPageDto>> Handle(GetTeamTasksQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var scope = new TaskScope(_tenant.ResolveCompanyId(request.CompanyId) ?? -1, actor.IsHr,
            actor.CanAssignTeam ? actor.EmployeeId : null, actor.UserUuid);
        var filter = new TaskFilter(request.Status, request.OpenOnly, request.Priority, request.AssigneeId,
            request.OverdueOnly ? Today : null, request.SearchTerm);
        var (items, total) = await _tasks.GetPagedAsync(scope, filter, request.PageNumber, request.PageSize, cancellationToken);
        var (open, review, overdue) = await _tasks.CountAsync(scope, Today, cancellationToken);
        return ApiResponse<TaskPageDto>.Success(new TaskPageDto(items.Select(t => TaskDto.From(t, actor, Today)).ToList(),
            total, request.PageNumber, request.PageSize, new TaskCountsDto(open, review, overdue)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TaskDto>>> Handle(GetMyTasksQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        IReadOnlyList<TaskItem> items = request.View == MyTasksView.Created
            ? actor.UserUuid.HasValue ? await _tasks.GetCreatedByAsync(actor.UserUuid.Value, actor.EmployeeId, cancellationToken) : new List<TaskItem>()
            : actor.EmployeeId.HasValue ? await _tasks.GetAssignedToAsync(actor.EmployeeId.Value, cancellationToken) : new List<TaskItem>();
        return ApiResponse<IReadOnlyList<TaskDto>>.Success(items.Select(t => TaskDto.From(t, actor, Today)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(GetTaskQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(request.Id, cancellationToken);
        return task == null || !actor.CanSee(task)
            ? ApiResponse<TaskDetailDto>.Fail(ResponseMessage.TaskNotFound.GetDescription())
            : ApiResponse<TaskDetailDto>.Success(TaskDetailDto.From(task, actor, Today));
    }
}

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
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TaskCommandHandlers(ITaskItemRepository tasks, IEmployeeRepository employees, ITaskActorResolver actors,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant)
    {
        _tenant = tenant;
        _tasks = tasks;
        _employees = employees;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<TaskDetailDto> FieldFail(string field, string message) =>
        ApiResponse<TaskDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private static ApiResponse<TaskDetailDto> NotAllowed() => ApiResponse<TaskDetailDto>.Fail(ResponseMessage.TaskActionNotAllowed.GetDescription());

    private static string NameOf(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    /// <summary>The employee the task goes to, checked against what the actor may do.</summary>
    private async Task<(Employee? Employee, ApiResponse<TaskDetailDto>? Error)> AssigneeAsync(TaskActor actor, int? assigneeId, int? companyId, CancellationToken cancellationToken)
    {
        var id = assigneeId ?? actor.EmployeeId;
        if (id == null)
            return (null, FieldFail("assigneeId", "Choose who does it."));
        var employee = await _employees.GetByIdAsync(id.Value, cancellationToken);
        if (employee == null || (companyId.HasValue && employee.CompanyId != companyId))
            return (null, FieldFail("assigneeId", "Choose an employee of this company."));
        if (employee.TerminationDate.HasValue && employee.TerminationDate.Value < Today)
            return (null, FieldFail("assigneeId", "That employee has left."));
        if (!actor.MayAssignTo(employee))
            return (null, FieldFail("assigneeId", "You can give tasks only to yourself or the people who report to you."));
        return (employee, null);
    }

    private async Task<ApiResponse<TaskDetailDto>> SavedAsync(TaskItem task, TaskActor actor, ResponseMessage message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _tasks.GetDetailAsync(task.Id, cancellationToken);
        return ApiResponse<TaskDetailDto>.Success(TaskDetailDto.From(saved!, actor, Today), message.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (request.DueDate < Today)
            return FieldFail("dueDate", "The due date cannot be in the past.");
        var (employee, error) = await AssigneeAsync(actor, request.AssigneeId, _tenant.ResolveCompanyId() ?? -1, cancellationToken);
        if (employee == null) return error!;

        var task = TaskItem.Create(employee.CompanyId, request.Title, request.Description, employee.Id, actor.EmployeeId,
            actor.Name, request.Priority, request.DueDate);
        task.CreatedBy = actor.UserUuid; // the DbContext stamps only times, so record who gave the task here
        await _tasks.AddAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        task.AddComment(TaskCommentKind.Activity, actor.UserId, actor.Name,
            employee.Id == actor.EmployeeId ? "Created the task." : $"Created the task for {NameOf(employee)}.", _clock.UtcNow);
        return await SavedAsync(task, actor, ResponseMessage.TaskCreated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(request.Id, cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(ResponseMessage.TaskNotFound.GetDescription());
        if (!actor.Actions(task).Edit)
            return NotAllowed();
        if (request.DueDate != task.DueDate && request.DueDate < Today)
            return FieldFail("dueDate", "The due date cannot be in the past.");

        var changes = new List<string>();
        var newAssignee = request.AssigneeId ?? task.AssignedToEmployeeId;
        if (newAssignee != task.AssignedToEmployeeId)
        {
            if (task.IsSelfTask && !actor.IsOwner(task))
                return FieldFail("assigneeId", "You can give tasks only to yourself or the people who report to you.");
            var (employee, error) = await AssigneeAsync(actor, newAssignee, task.CompanyId, cancellationToken);
            if (employee == null) return error!;
            task.Reassign(employee.Id);
            changes.Add($"gave it to {NameOf(employee)}");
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

        return await SavedAsync(task, actor, ResponseMessage.TaskUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(MoveTaskCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(request.Id, cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(ResponseMessage.TaskNotFound.GetDescription());

        var can = actor.Actions(task);
        var (allowed, apply, line) = request.Move switch
        {
            TaskMove.Start => (can.Start, (Action)task.Start, "Started work."),
            TaskMove.Pause => (can.Pause, task.Pause, "Moved it back to to do."),
            TaskMove.Submit => (can.Submit, task.Submit, "Handed it in for review."),
            TaskMove.Complete => (can.Complete, () => task.Complete(_clock.UtcNow), "Marked it done."),
            TaskMove.SendBack => (can.SendBack, task.SendBack, "Sent it back."),
            TaskMove.Reopen => (can.Reopen, task.Reopen, "Reopened it."),
            _ => (can.Cancel, task.Cancel, "Cancelled it.")
        };
        if (!allowed)
            return NotAllowed();

        apply();
        task.AddComment(TaskCommentKind.Activity, actor.UserId, actor.Name, line, _clock.UtcNow);
        if (!string.IsNullOrWhiteSpace(request.Comment))
            task.AddComment(TaskCommentKind.Comment, actor.UserId, actor.Name, request.Comment, _clock.UtcNow);
        return await SavedAsync(task, actor, ResponseMessage.TaskStatusUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaskDetailDto>> Handle(AddTaskCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var task = await _tasks.GetDetailAsync(request.Id, cancellationToken);
        if (task == null || !actor.CanSee(task))
            return ApiResponse<TaskDetailDto>.Fail(ResponseMessage.TaskNotFound.GetDescription());

        task.AddComment(TaskCommentKind.Comment, actor.UserId, actor.Name, request.Body, _clock.UtcNow);
        return await SavedAsync(task, actor, ResponseMessage.TaskCommentAdded, cancellationToken);
    }
}
