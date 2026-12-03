using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Overtime.Commands;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Application.Features.Overtime.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Overtime requests: employees ask, their manager or HR approves, payroll pays.
/// </summary>
[ApiController]
[Route("api/v1/overtime")]
[RequiresModule(ModuleCodes.Overtime)]
public class OvertimeController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OvertimeController"/> class.
    /// </summary>
    public OvertimeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lists requests the caller reviews (HR: everyone's; manager: direct reports'), with the total hours.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimePageDto>> GetList([FromQuery] GetOvertimeListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's requests.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<IReadOnlyList<OvertimeRequestDto>>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyOvertimeQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee asks for overtime on a day (an end time before the start means the next day).
    /// </summary>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<OvertimeRequestDto>> Create([FromBody] CreateOvertimeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// The signed-in employee withdraws a pending request.
    /// </summary>
    [HttpPost("me/{id:int}/cancel")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<OvertimeRequestDto>> Cancel(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelOvertimeCommand(id), cancellationToken);

    /// <summary>
    /// Approves a pending request, with an optional comment.
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimeRequestDto>> Approve(int id, [FromBody] ReviewOvertimeRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewOvertimeCommand(id, true, body?.Comments), cancellationToken);

    /// <summary>
    /// Rejects a pending request with a reason.
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimeRequestDto>> Reject(int id, [FromBody] ReviewOvertimeRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewOvertimeCommand(id, false, body?.Comments), cancellationToken);
}
