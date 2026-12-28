using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Exits.Commands;
using Workora.Application.Features.Exits.DTOs;
using Workora.Application.Features.Exits.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Resignations and exits: an employee resigns, HR accepts it (or starts an exit, such as a termination), the clearance and asset returns are
/// done, and HR completes the exit on or after the last working day.
/// </summary>
[ApiController]
[Route("api/v1/exits")]
[RequiresModule(ModuleCodes.Lifecycle)]
public class ExitsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExitsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ExitsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region The employee
    /// <summary>
    /// The signed-in employee's latest exit, and whether they may resign or withdraw now.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee's exit, if any.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Exits.Self)]
    public async Task<ApiResponse<MyExitDto>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyExitQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee resigns, asking for a last working day (today or later, at most 180 days ahead).
    /// </summary>
    /// <param name="command">The last working day asked for and the reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee's exit.</returns>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Exits.Self)]
    public async Task<ApiResponse<MyExitDto>> Resign([FromBody] ResignCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// The signed-in employee withdraws their resignation, until HR accepts it.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employee's exit.</returns>
    [HttpPost("me/withdraw")]
    [Authorize(Policy = PolicyNames.Exits.Self)]
    public async Task<ApiResponse<MyExitDto>> WithdrawMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new WithdrawMyResignationCommand(), cancellationToken);
    #endregion

    #region HR and finance
    /// <summary>
    /// Lists the active company's exits, newest first, with the clearance and the assets still out.
    /// </summary>
    /// <param name="status">Only exits in this state.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exits and how many wait to be accepted and are in clearance.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Exits.View)]
    public async Task<ApiResponse<ExitListDto>> GetExits([FromQuery] ExitStatus? status = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExitsQuery(status), cancellationToken);

    /// <summary>
    /// The employees HR may start an exit for (not left; those with one in progress are marked).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The employees.</returns>
    [HttpGet("candidates")]
    [Authorize(Policy = PolicyNames.Exits.Manage)]
    public async Task<ApiResponse<IReadOnlyList<ExitCandidateDto>>> GetCandidates(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExitCandidatesQuery(), cancellationToken);

    /// <summary>
    /// One exit with its clearance and the assets still out.
    /// </summary>
    /// <param name="id">The exit ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Exits.View)]
    public async Task<ApiResponse<ExitDto>> GetExit(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExitQuery(id), cancellationToken);

    /// <summary>
    /// HR starts an exit (a resignation received another way, or a termination); it goes straight to clearance.
    /// </summary>
    /// <param name="command">The employee, the kind, the last working day and the reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Exits.Manage)]
    public async Task<ApiResponse<ExitDto>> Start([FromBody] StartExitCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// HR accepts a resignation with the agreed last working day.
    /// </summary>
    /// <param name="id">The exit ID.</param>
    /// <param name="body">The last working day and an optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = PolicyNames.Exits.Manage)]
    public async Task<ApiResponse<ExitDto>> Accept(Guid id, [FromBody] AcceptExitRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AcceptExitCommand(id, body.LastWorkingDay, body.Note), cancellationToken);

    /// <summary>
    /// HR withdraws an exit in progress; the employee stays.
    /// </summary>
    /// <param name="id">The exit ID.</param>
    /// <param name="body">Why it is withdrawn.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpPost("{id:guid}/withdraw")]
    [Authorize(Policy = PolicyNames.Exits.Manage)]
    public async Task<ApiResponse<ExitDto>> Withdraw(Guid id, [FromBody] WithdrawExitRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new WithdrawExitCommand(id, body.Note), cancellationToken);

    /// <summary>
    /// Ticks or unticks a clearance step (HR any step; finance the settlement step).
    /// </summary>
    /// <param name="id">The exit ID.</param>
    /// <param name="itemId">The step ID.</param>
    /// <param name="body">Done or not, and an optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpPatch("{id:guid}/items/{itemId:guid}")]
    [Authorize(Policy = PolicyNames.Exits.View)]
    public async Task<ApiResponse<ExitDto>> MarkItem(Guid id, Guid itemId, [FromBody] MarkExitItemRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MarkExitItemCommand(id, itemId, body.Done, body.Note), cancellationToken);

    /// <summary>
    /// HR completes the exit on or after the last working day, once every step is done and every asset returned: the employment ends.
    /// </summary>
    /// <param name="id">The exit ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The exit.</returns>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = PolicyNames.Exits.Manage)]
    public async Task<ApiResponse<ExitDto>> Complete(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CompleteExitCommand(id), cancellationToken);
    #endregion
}
