using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Performance.Queries;
using Workora.Shared.Constants;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Review cycles, reviews and goals.</summary>
[ApiController]
[Route("api/v1/performance")]
[RequiresModule(ModuleCodes.Performance)]
[Authorize(Policy = PolicyNames.Performance.Self)]
public class PerformanceController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="PerformanceController"/> class.</summary>
    public PerformanceController(IMediator mediator) => _mediator = mediator;

    // ------------------------------------------------------------ cycles (HR)

    /// <summary>Cycles of the active company with review counts.</summary>
    [HttpGet("cycles")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<IReadOnlyList<CycleDto>>> GetCycles([FromQuery] int? companyId, CancellationToken cancellationToken = default) => await _mediator.Send(new GetCyclesQuery(companyId), cancellationToken);

    /// <summary>A cycle with every review in it.</summary>
    [HttpGet("cycles/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> GetCycle(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new GetCycleQuery(id), cancellationToken);

    /// <summary>Opens a cycle.</summary>
    [HttpPost("cycles")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> CreateCycle([FromBody] CreateCycleCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command, cancellationToken);

    /// <summary>Changes an open cycle.</summary>
    [HttpPut("cycles/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> UpdateCycle(int id, [FromBody] UpdateCycleCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>Adds employees: <c>everyone</c> current, or the <c>employeeIds</c> given.</summary>
    [HttpPost("cycles/{id:int}/participants")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> AddParticipants(int id, [FromBody] AddParticipantsCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>Closes a cycle once every review is final.</summary>
    [HttpPost("cycles/{id:int}/close")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> CloseCycle(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new CloseCycleCommand(id), cancellationToken);

    // ------------------------------------------------------------ reviews

    /// <summary>Reviews the caller writes (managers) or all of them (HR).</summary>
    [HttpGet("appraisals")]
    [Authorize(Policy = PolicyNames.Performance.View)]
    public async Task<ApiResponse<AppraisalPageDto>> GetAppraisals([FromQuery] GetAppraisalsQuery query, CancellationToken cancellationToken = default) => await _mediator.Send(query, cancellationToken);

    /// <summary>The caller's own reviews.</summary>
    [HttpGet("appraisals/me")]
    public async Task<ApiResponse<IReadOnlyList<AppraisalDto>>> GetMyAppraisals(CancellationToken cancellationToken = default) => await _mediator.Send(new GetMyAppraisalsQuery(), cancellationToken);

    /// <summary>One review, if the caller may see it.</summary>
    [HttpGet("appraisals/{id:int}")]
    public async Task<ApiResponse<AppraisalDto>> GetAppraisal(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new GetAppraisalQuery(id), cancellationToken);

    /// <summary>The employee hands in their self review.</summary>
    [HttpPost("appraisals/{id:int}/self-review")]
    public async Task<ApiResponse<AppraisalDto>> SelfReview(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.SelfReview, body.Rating, body.Comments), cancellationToken);

    /// <summary>The reviewer (or HR) writes the manager review.</summary>
    [HttpPost("appraisals/{id:int}/manager-review")]
    public async Task<ApiResponse<AppraisalDto>> ManagerReview(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.ManagerReview, body.Rating, body.Comments), cancellationToken);

    /// <summary>HR signs off the final rating.</summary>
    [HttpPost("appraisals/{id:int}/finalize")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> Finalize(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.Finalize, body.Rating, body.Comments), cancellationToken);

    /// <summary>HR goes on without the self review.</summary>
    [HttpPost("appraisals/{id:int}/skip-self-review")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> SkipSelfReview(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.SkipSelfReview), cancellationToken);

    /// <summary>HR gives the manager review back for another look.</summary>
    [HttpPost("appraisals/{id:int}/return-to-manager")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> ReturnToManager(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.ReturnToManager), cancellationToken);

    /// <summary>Changes who writes the manager review (empty means HR).</summary>
    [HttpPut("appraisals/{id:int}/reviewer")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> ChangeReviewer(int id, [FromBody] ChangeReviewerRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new ChangeReviewerCommand(id, body.ReviewerEmployeeId), cancellationToken);

    /// <summary>Takes an employee out of a cycle (not once final).</summary>
    [HttpDelete("appraisals/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<bool>> RemoveAppraisal(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new RemoveAppraisalCommand(id), cancellationToken);

    // ------------------------------------------------------------ goals

    /// <summary>The caller's own goals.</summary>
    [HttpGet("goals/me")]
    public async Task<ApiResponse<IReadOnlyList<GoalDto>>> GetMyGoals(CancellationToken cancellationToken = default) => await _mediator.Send(new GetMyGoalsQuery(), cancellationToken);

    /// <summary>Goals of the caller's direct reports (managers) or everyone (HR).</summary>
    [HttpGet("goals")]
    [Authorize(Policy = PolicyNames.Performance.View)]
    public async Task<ApiResponse<GoalPageDto>> GetGoals([FromQuery] GetGoalsQuery query, CancellationToken cancellationToken = default) => await _mediator.Send(query, cancellationToken);

    /// <summary>Sets a goal (for the caller when no employee is given).</summary>
    [HttpPost("goals")]
    public async Task<ApiResponse<GoalDto>> CreateGoal([FromBody] CreateGoalCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command, cancellationToken);

    /// <summary>Changes a goal.</summary>
    [HttpPut("goals/{id:int}")]
    public async Task<ApiResponse<GoalDto>> UpdateGoal(int id, [FromBody] UpdateGoalCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>Records progress (0 to 100; 100 completes it).</summary>
    [HttpPost("goals/{id:int}/progress")]
    public async Task<ApiResponse<GoalDto>> UpdateProgress(int id, [FromBody] UpdateGoalProgressRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new UpdateGoalProgressCommand(id, body.Progress, body.Note), cancellationToken);

    /// <summary>Drops a goal.</summary>
    [HttpPost("goals/{id:int}/cancel")]
    public async Task<ApiResponse<GoalDto>> CancelGoal(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new CancelGoalCommand(id), cancellationToken);
}
