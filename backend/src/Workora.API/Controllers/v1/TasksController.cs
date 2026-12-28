using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Tasks.Commands;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.Tasks.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Tasks: give, track, review and discuss work.</summary>
[ApiController]
[Route("api/v1/tasks")]
[RequiresModule(ModuleCodes.Tasks)]
[Authorize(Policy = PolicyNames.Tasks.View)]
public class TasksController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public TasksController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Tasks
    /// <summary>
    /// Team tasks with open, in-review and overdue counts.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of tasks and the counts.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Tasks.Create)]
    public async Task<ApiResponse<TaskPageDto>> GetTeam([FromQuery] GetTeamTasksQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// The caller's tasks: given to them (<c>view=1</c>) or given by them to others (<c>view=2</c>).
    /// </summary>
    /// <param name="view">Given to the caller (1) or given by the caller to others (2).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's tasks.</returns>
    [HttpGet("me")]
    public async Task<ApiResponse<IReadOnlyList<TaskDto>>> GetMine([FromQuery] MyTasksView view = MyTasksView.Assigned, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTasksQuery(view), cancellationToken);

    /// <summary>
    /// A task with its comments and activity.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpGet("{id:guid}")]
    public async Task<ApiResponse<TaskDetailDto>> Get(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTaskQuery(id), cancellationToken);

    /// <summary>
    /// Creates a task for the caller or someone they may assign to.
    /// </summary>
    /// <param name="command">The task details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost]
    public async Task<ApiResponse<TaskDetailDto>> Create([FromBody] CreateTaskCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes an open task.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="command">The task details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPut("{id:guid}")]
    public async Task<ApiResponse<TaskDetailDto>> Update(Guid id, [FromBody] UpdateTaskCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Adds a comment.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/comments")]
    public async Task<ApiResponse<TaskDetailDto>> Comment(Guid id, [FromBody] AddTaskCommentRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddTaskCommentCommand(id, body.Body), cancellationToken);

    /// <summary>
    /// Starts work.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/start")]
    public async Task<ApiResponse<TaskDetailDto>> Start(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Start, body, cancellationToken);

    /// <summary>
    /// Back to to do.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/pause")]
    public async Task<ApiResponse<TaskDetailDto>> Pause(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Pause, body, cancellationToken);

    /// <summary>
    /// Hands it in for review.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/submit")]
    public async Task<ApiResponse<TaskDetailDto>> Submit(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Submit, body, cancellationToken);

    /// <summary>
    /// Marks it done.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/complete")]
    public async Task<ApiResponse<TaskDetailDto>> Complete(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Complete, body, cancellationToken);

    /// <summary>
    /// Sends it back from review (comment required).
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/send-back")]
    public async Task<ApiResponse<TaskDetailDto>> SendBack(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.SendBack, body, cancellationToken);

    /// <summary>
    /// Reopens a done task.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/reopen")]
    public async Task<ApiResponse<TaskDetailDto>> Reopen(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Reopen, body, cancellationToken);

    /// <summary>
    /// Cancels an open task.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the task and its comments.</returns>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ApiResponse<TaskDetailDto>> Cancel(Guid id, [FromBody] MoveTaskRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TaskMove.Cancel, body, cancellationToken);

    #endregion

    #region Helpers
    /// <summary>
    /// Sends a move on a task.
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="move">The move to make.</param>
    /// <param name="body">The comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    private async Task<ApiResponse<TaskDetailDto>> Move(Guid id, TaskMove move, MoveTaskRequest? body, CancellationToken cancellationToken)
        => await _mediator.Send(new MoveTaskCommand(id, move, body?.Comment), cancellationToken);

    #endregion
}
