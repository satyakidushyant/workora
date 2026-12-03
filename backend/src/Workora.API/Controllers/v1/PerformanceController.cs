using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Performance;
using Workora.Shared.Constants;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Review cycles, reviews and goals.</summary>
[ApiController]
[Route("api/v1/performance")]
[RequiresModule(ModuleCodes.Performance)]
[Authorize(Policy = "performance.self")]
public class PerformanceController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="PerformanceController"/> class.</summary>
    public PerformanceController(IMediator mediator) => _mediator = mediator;

    // ------------------------------------------------------------ cycles (HR)

    /// <summary>Cycles of the active company with review counts.</summary>
    [HttpGet("cycles")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<IReadOnlyList<CycleDto>>> GetCycles([FromQuery] int? companyId) => _mediator.Send(new GetCyclesQuery(companyId));

    /// <summary>A cycle with every review in it.</summary>
    [HttpGet("cycles/{id:int}")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<CycleDetailDto>> GetCycle(int id) => _mediator.Send(new GetCycleQuery(id));

    /// <summary>Opens a cycle.</summary>
    [HttpPost("cycles")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<CycleDetailDto>> CreateCycle([FromBody] CreateCycleCommand command) => _mediator.Send(command);

    /// <summary>Changes an open cycle.</summary>
    [HttpPut("cycles/{id:int}")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<CycleDetailDto>> UpdateCycle(int id, [FromBody] UpdateCycleCommand command) => _mediator.Send(command with { Id = id });

    /// <summary>Adds employees: <c>everyone</c> current, or the <c>employeeIds</c> given.</summary>
    [HttpPost("cycles/{id:int}/participants")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<CycleDetailDto>> AddParticipants(int id, [FromBody] AddParticipantsCommand command) => _mediator.Send(command with { Id = id });

    /// <summary>Closes a cycle once every review is final.</summary>
    [HttpPost("cycles/{id:int}/close")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<CycleDetailDto>> CloseCycle(int id) => _mediator.Send(new CloseCycleCommand(id));

    // ------------------------------------------------------------ reviews

    /// <summary>Reviews the caller writes (managers) or all of them (HR).</summary>
    [HttpGet("appraisals")]
    [Authorize(Policy = "performance.view")]
    public Task<ApiResponse<AppraisalPageDto>> GetAppraisals([FromQuery] GetAppraisalsQuery query) => _mediator.Send(query);

    /// <summary>The caller's own reviews.</summary>
    [HttpGet("appraisals/me")]
    public Task<ApiResponse<IReadOnlyList<AppraisalDto>>> GetMyAppraisals() => _mediator.Send(new GetMyAppraisalsQuery());

    /// <summary>One review, if the caller may see it.</summary>
    [HttpGet("appraisals/{id:int}")]
    public Task<ApiResponse<AppraisalDto>> GetAppraisal(int id) => _mediator.Send(new GetAppraisalQuery(id));

    /// <summary>The employee hands in their self review.</summary>
    [HttpPost("appraisals/{id:int}/self-review")]
    public Task<ApiResponse<AppraisalDto>> SelfReview(int id, [FromBody] RateAppraisalRequest body) =>
        _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.SelfReview, body.Rating, body.Comments));

    /// <summary>The reviewer (or HR) writes the manager review.</summary>
    [HttpPost("appraisals/{id:int}/manager-review")]
    public Task<ApiResponse<AppraisalDto>> ManagerReview(int id, [FromBody] RateAppraisalRequest body) =>
        _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.ManagerReview, body.Rating, body.Comments));

    /// <summary>HR signs off the final rating.</summary>
    [HttpPost("appraisals/{id:int}/finalize")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<AppraisalDto>> Finalize(int id, [FromBody] RateAppraisalRequest body) =>
        _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.Finalize, body.Rating, body.Comments));

    /// <summary>HR goes on without the self review.</summary>
    [HttpPost("appraisals/{id:int}/skip-self-review")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<AppraisalDto>> SkipSelfReview(int id) => _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.SkipSelfReview));

    /// <summary>HR gives the manager review back for another look.</summary>
    [HttpPost("appraisals/{id:int}/return-to-manager")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<AppraisalDto>> ReturnToManager(int id) => _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.ReturnToManager));

    /// <summary>Changes who writes the manager review (empty means HR).</summary>
    [HttpPut("appraisals/{id:int}/reviewer")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<AppraisalDto>> ChangeReviewer(int id, [FromBody] ChangeReviewerRequest body) =>
        _mediator.Send(new ChangeReviewerCommand(id, body.ReviewerEmployeeId));

    /// <summary>Takes an employee out of a cycle (not once final).</summary>
    [HttpDelete("appraisals/{id:int}")]
    [Authorize(Policy = "performance.manage")]
    public Task<ApiResponse<bool>> RemoveAppraisal(int id) => _mediator.Send(new RemoveAppraisalCommand(id));

    // ------------------------------------------------------------ goals

    /// <summary>The caller's own goals.</summary>
    [HttpGet("goals/me")]
    public Task<ApiResponse<IReadOnlyList<GoalDto>>> GetMyGoals() => _mediator.Send(new GetMyGoalsQuery());

    /// <summary>Goals of the caller's direct reports (managers) or everyone (HR).</summary>
    [HttpGet("goals")]
    [Authorize(Policy = "performance.view")]
    public Task<ApiResponse<GoalPageDto>> GetGoals([FromQuery] GetGoalsQuery query) => _mediator.Send(query);

    /// <summary>Sets a goal (for the caller when no employee is given).</summary>
    [HttpPost("goals")]
    public Task<ApiResponse<GoalDto>> CreateGoal([FromBody] CreateGoalCommand command) => _mediator.Send(command);

    /// <summary>Changes a goal.</summary>
    [HttpPut("goals/{id:int}")]
    public Task<ApiResponse<GoalDto>> UpdateGoal(int id, [FromBody] UpdateGoalCommand command) => _mediator.Send(command with { Id = id });

    /// <summary>Records progress (0 to 100; 100 completes it).</summary>
    [HttpPost("goals/{id:int}/progress")]
    public Task<ApiResponse<GoalDto>> UpdateProgress(int id, [FromBody] UpdateGoalProgressRequest body) =>
        _mediator.Send(new UpdateGoalProgressCommand(id, body.Progress, body.Note));

    /// <summary>Drops a goal.</summary>
    [HttpPost("goals/{id:int}/cancel")]
    public Task<ApiResponse<GoalDto>> CancelGoal(int id) => _mediator.Send(new CancelGoalCommand(id));
}
