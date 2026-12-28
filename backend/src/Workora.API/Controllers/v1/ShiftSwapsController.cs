using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Shift swaps between colleagues: an employee asks, the colleague accepts or declines, HR approves or rejects.
/// </summary>
[ApiController]
[Route("api/v1/shifts/swaps")]
[RequiresModule(ModuleCodes.Shifts)]
public class ShiftSwapsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftSwapsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ShiftSwapsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Shift swaps
    /// <summary>
    /// Lists the swaps the caller sees (HR: every one of the company; others: those they asked or were asked), newest first.
    /// </summary>
    /// <param name="status">Only swaps in this state.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The swaps, what the caller may do with each and how many wait for them.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapListDto>> GetSwaps([FromQuery] ShiftSwapStatus? status = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftSwapsQuery(status), cancellationToken);

    /// <summary>
    /// The caller's shift on a day and the colleagues working another shift that day, for the request form.
    /// </summary>
    /// <param name="date">The day.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The caller's shift, the colleagues and the days allowed.</returns>
    [HttpGet("options")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapOptionsDto>> GetOptions([FromQuery] DateOnly date, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetShiftSwapOptionsQuery(date), cancellationToken);

    /// <summary>
    /// Asks a colleague of the same company to swap shifts on a day after today (up to 60 days ahead). Both must have different shifts
    /// that day and no other open swap for it.
    /// </summary>
    /// <param name="command">The colleague, the day and the reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request, waiting for the colleague.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapDto>> Ask([FromBody] RequestShiftSwapCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// The colleague accepts; the request goes to HR.
    /// </summary>
    /// <param name="id">The swap ID.</param>
    /// <param name="body">An optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request.</returns>
    [HttpPost("{id:guid}/accept")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapDto>> Accept(Guid id, [FromBody] ShiftSwapNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AnswerShiftSwapCommand(id, true, body?.Note), cancellationToken);

    /// <summary>
    /// The colleague declines.
    /// </summary>
    /// <param name="id">The swap ID.</param>
    /// <param name="body">An optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request.</returns>
    [HttpPost("{id:guid}/decline")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapDto>> Decline(Guid id, [FromBody] ShiftSwapNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AnswerShiftSwapCommand(id, false, body?.Note), cancellationToken);

    /// <summary>
    /// HR approves a swap the colleague accepted: both rosters change for that day only. Refused when either roster changed since.
    /// </summary>
    /// <param name="id">The swap ID.</param>
    /// <param name="body">An optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request.</returns>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftSwapDto>> Approve(Guid id, [FromBody] ShiftSwapNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApproveShiftSwapCommand(id, body?.Note), cancellationToken);

    /// <summary>
    /// HR rejects an open swap.
    /// </summary>
    /// <param name="id">The swap ID.</param>
    /// <param name="body">An optional reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Shifts.Manage)]
    public async Task<ApiResponse<ShiftSwapDto>> Reject(Guid id, [FromBody] ShiftSwapNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RejectShiftSwapCommand(id, body?.Note), cancellationToken);

    /// <summary>
    /// The employee who asked withdraws an open swap.
    /// </summary>
    /// <param name="id">The swap ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The request.</returns>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Shifts.View)]
    public async Task<ApiResponse<ShiftSwapDto>> Cancel(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelShiftSwapCommand(id), cancellationToken);
    #endregion
}
