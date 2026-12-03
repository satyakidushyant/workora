using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Performance.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public PerformanceController(IMediator mediator) => _mediator = mediator;
    // ------------------------------------------------------------ cycles (HR)

    #region Review cycles
    /// <summary>
    /// Cycles of the active company with review counts.
    /// </summary>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review cycles.</returns>
    [HttpGet("cycles")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<IReadOnlyList<CycleDto>>> GetCycles([FromQuery] int? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCyclesQuery(companyId), cancellationToken);

    /// <summary>
    /// A cycle with every review in it.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the cycle and its reviews.</returns>
    [HttpGet("cycles/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> GetCycle(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCycleQuery(id), cancellationToken);

    /// <summary>
    /// Opens a cycle.
    /// </summary>
    /// <param name="command">The details to save.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the cycle and its reviews.</returns>
    [HttpPost("cycles")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> CreateCycle([FromBody] CreateCycleCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes an open cycle.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="command">The details to save.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the cycle and its reviews.</returns>
    [HttpPut("cycles/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> UpdateCycle(int id, [FromBody] UpdateCycleCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Adds employees: <c>everyone</c> current, or the <c>employeeIds</c> given.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="command">The details to save.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the cycle and its reviews.</returns>
    [HttpPost("cycles/{id:int}/participants")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> AddParticipants(int id, [FromBody] AddParticipantsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Closes a cycle once every review is final.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the cycle and its reviews.</returns>
    [HttpPost("cycles/{id:int}/close")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<CycleDetailDto>> CloseCycle(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CloseCycleCommand(id), cancellationToken); // ------------------------------------------------------------ reviews

    #endregion

    #region Reviews
    /// <summary>
    /// Reviews the caller writes (managers) or all of them (HR).
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of reviews.</returns>
    [HttpGet("appraisals")]
    [Authorize(Policy = PolicyNames.Performance.View)]
    public async Task<ApiResponse<AppraisalPageDto>> GetAppraisals([FromQuery] GetAppraisalsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// The caller's own reviews.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's reviews.</returns>
    [HttpGet("appraisals/me")]
    public async Task<ApiResponse<IReadOnlyList<AppraisalDto>>> GetMyAppraisals(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyAppraisalsQuery(), cancellationToken);

    /// <summary>
    /// One review, if the caller may see it.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpGet("appraisals/{id:int}")]
    public async Task<ApiResponse<AppraisalDto>> GetAppraisal(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAppraisalQuery(id), cancellationToken);

    /// <summary>
    /// The employee hands in their self review.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="body">The ratings and comments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPost("appraisals/{id:int}/self-review")]
    public async Task<ApiResponse<AppraisalDto>> SelfReview(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.SelfReview, body.Rating, body.Comments), cancellationToken);

    /// <summary>
    /// The reviewer (or HR) writes the manager review.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="body">The ratings and comments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPost("appraisals/{id:int}/manager-review")]
    public async Task<ApiResponse<AppraisalDto>> ManagerReview(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.ManagerReview, body.Rating, body.Comments), cancellationToken);

    /// <summary>
    /// HR signs off the final rating.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="body">The ratings and comments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPost("appraisals/{id:int}/finalize")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> Finalize(int id, [FromBody] RateAppraisalRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RateAppraisalCommand(id, AppraisalStep.Finalize, body.Rating, body.Comments), cancellationToken);

    /// <summary>
    /// HR goes on without the self review.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPost("appraisals/{id:int}/skip-self-review")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> SkipSelfReview(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.SkipSelfReview), cancellationToken);

    /// <summary>
    /// HR gives the manager review back for another look.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPost("appraisals/{id:int}/return-to-manager")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> ReturnToManager(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveAppraisalCommand(id, AppraisalMove.ReturnToManager), cancellationToken);

    /// <summary>
    /// Changes who writes the manager review (empty means HR).
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="body">The ratings and comments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the review.</returns>
    [HttpPut("appraisals/{id:int}/reviewer")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<AppraisalDto>> ChangeReviewer(int id, [FromBody] ChangeReviewerRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangeReviewerCommand(id, body.ReviewerEmployeeId), cancellationToken);

    /// <summary>
    /// Takes an employee out of a cycle (not once final).
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpDelete("appraisals/{id:int}")]
    [Authorize(Policy = PolicyNames.Performance.Manage)]
    public async Task<ApiResponse<bool>> RemoveAppraisal(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RemoveAppraisalCommand(id), cancellationToken); // ------------------------------------------------------------ goals

    #endregion

    #region Goals
    /// <summary>
    /// The caller's own goals.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's goals.</returns>
    [HttpGet("goals/me")]
    public async Task<ApiResponse<IReadOnlyList<GoalDto>>> GetMyGoals(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyGoalsQuery(), cancellationToken);

    /// <summary>
    /// Goals of the caller's direct reports (managers) or everyone (HR).
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of goals.</returns>
    [HttpGet("goals")]
    [Authorize(Policy = PolicyNames.Performance.View)]
    public async Task<ApiResponse<GoalPageDto>> GetGoals([FromQuery] GetGoalsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Sets a goal (for the caller when no employee is given).
    /// </summary>
    /// <param name="command">The details to save.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the goal.</returns>
    [HttpPost("goals")]
    public async Task<ApiResponse<GoalDto>> CreateGoal([FromBody] CreateGoalCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes a goal.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="command">The details to save.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the goal.</returns>
    [HttpPut("goals/{id:int}")]
    public async Task<ApiResponse<GoalDto>> UpdateGoal(int id, [FromBody] UpdateGoalCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Records progress (0 to 100; 100 completes it).
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="body">The ratings and comments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the goal.</returns>
    [HttpPost("goals/{id:int}/progress")]
    public async Task<ApiResponse<GoalDto>> UpdateProgress(int id, [FromBody] UpdateGoalProgressRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateGoalProgressCommand(id, body.Progress, body.Note), cancellationToken);

    /// <summary>
    /// Drops a goal.
    /// </summary>
    /// <param name="id">The ID of the cycle, review or goal.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the goal.</returns>
    [HttpPost("goals/{id:int}/cancel")]
    public async Task<ApiResponse<GoalDto>> CancelGoal(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelGoalCommand(id), cancellationToken);

    #endregion
}
