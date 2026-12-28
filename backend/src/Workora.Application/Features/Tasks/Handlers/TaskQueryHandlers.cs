using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Tasks.Common;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.Tasks.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tasks.Handlers;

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
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TaskQueryHandlers(ITaskItemRepository tasks, ITaskActorResolver actors, ITenantContext tenant, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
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
        var scope = new TaskScope(await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, actor.IsHr,
            actor.CanAssignTeam ? actor.EmployeeId : null, actor.UserUuid);
        var filter = new TaskFilter(request.Status, request.OpenOnly, request.Priority, await _ids.FilterIdAsync<Employee>(request.AssigneeId, cancellationToken),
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
        var task = await _tasks.GetDetailAsync(await _ids.IdOrNoMatchAsync<TaskItem>(request.Id, cancellationToken), cancellationToken);
        return task == null || !actor.CanSee(task)
            ? ApiResponse<TaskDetailDto>.Fail(TaskMessages.NotFound)
            : ApiResponse<TaskDetailDto>.Success(TaskDetailDto.From(task, actor, Today));
    }
}
