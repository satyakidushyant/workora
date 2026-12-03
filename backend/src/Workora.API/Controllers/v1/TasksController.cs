using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Tasks;
using Workora.Shared.Constants;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Tasks: give, track, review and discuss work.</summary>
[ApiController]
[Route("api/v1/tasks")]
[RequiresModule(ModuleCodes.Tasks)]
[Authorize(Policy = "tasks.view")]
public class TasksController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="TasksController"/> class.</summary>
    public TasksController(IMediator mediator) => _mediator = mediator;

    /// <summary>Team tasks with open, in-review and overdue counts.</summary>
    [HttpGet]
    [Authorize(Policy = "tasks.create")]
    public Task<ApiResponse<TaskPageDto>> GetTeam([FromQuery] GetTeamTasksQuery query) => _mediator.Send(query);

    /// <summary>The caller's tasks: given to them (<c>view=1</c>) or given by them to others (<c>view=2</c>).</summary>
    [HttpGet("me")]
    public Task<ApiResponse<IReadOnlyList<TaskDto>>> GetMine([FromQuery] MyTasksView view = MyTasksView.Assigned) => _mediator.Send(new GetMyTasksQuery(view));

    /// <summary>A task with its comments and activity.</summary>
    [HttpGet("{id:int}")]
    public Task<ApiResponse<TaskDetailDto>> Get(int id) => _mediator.Send(new GetTaskQuery(id));

    /// <summary>Creates a task for the caller or someone they may assign to.</summary>
    [HttpPost]
    public Task<ApiResponse<TaskDetailDto>> Create([FromBody] CreateTaskCommand command) => _mediator.Send(command);

    /// <summary>Changes an open task.</summary>
    [HttpPut("{id:int}")]
    public Task<ApiResponse<TaskDetailDto>> Update(int id, [FromBody] UpdateTaskCommand command) => _mediator.Send(command with { Id = id });

    /// <summary>Adds a comment.</summary>
    [HttpPost("{id:int}/comments")]
    public Task<ApiResponse<TaskDetailDto>> Comment(int id, [FromBody] AddTaskCommentRequest body) => _mediator.Send(new AddTaskCommentCommand(id, body.Body));

    /// <summary>Starts work.</summary>
    [HttpPost("{id:int}/start")]
    public Task<ApiResponse<TaskDetailDto>> Start(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Start, body);

    /// <summary>Back to to do.</summary>
    [HttpPost("{id:int}/pause")]
    public Task<ApiResponse<TaskDetailDto>> Pause(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Pause, body);

    /// <summary>Hands it in for review.</summary>
    [HttpPost("{id:int}/submit")]
    public Task<ApiResponse<TaskDetailDto>> Submit(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Submit, body);

    /// <summary>Marks it done.</summary>
    [HttpPost("{id:int}/complete")]
    public Task<ApiResponse<TaskDetailDto>> Complete(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Complete, body);

    /// <summary>Sends it back from review (comment required).</summary>
    [HttpPost("{id:int}/send-back")]
    public Task<ApiResponse<TaskDetailDto>> SendBack(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.SendBack, body);

    /// <summary>Reopens a done task.</summary>
    [HttpPost("{id:int}/reopen")]
    public Task<ApiResponse<TaskDetailDto>> Reopen(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Reopen, body);

    /// <summary>Cancels an open task.</summary>
    [HttpPost("{id:int}/cancel")]
    public Task<ApiResponse<TaskDetailDto>> Cancel(int id, [FromBody] MoveTaskRequest? body) => Move(id, TaskMove.Cancel, body);

    private Task<ApiResponse<TaskDetailDto>> Move(int id, TaskMove move, MoveTaskRequest? body) =>
        _mediator.Send(new MoveTaskCommand(id, move, body?.Comment));
}
