using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Overtime;
using Workora.Shared.Constants;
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
    [Authorize(Policy = "overtime.view")]
    public async Task<ApiResponse<OvertimePageDto>> GetList([FromQuery] GetOvertimeListQuery query)
        => await _mediator.Send(query);

    /// <summary>
    /// Lists the signed-in employee's requests.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = "overtime.self")]
    public async Task<ApiResponse<IReadOnlyList<OvertimeRequestDto>>> GetMine()
        => await _mediator.Send(new GetMyOvertimeQuery());

    /// <summary>
    /// The signed-in employee asks for overtime on a day (an end time before the start means the next day).
    /// </summary>
    [HttpPost("me")]
    [Authorize(Policy = "overtime.self")]
    public async Task<ApiResponse<OvertimeRequestDto>> Create([FromBody] CreateOvertimeCommand command)
        => await _mediator.Send(command);

    /// <summary>
    /// The signed-in employee withdraws a pending request.
    /// </summary>
    [HttpPost("me/{id:int}/cancel")]
    [Authorize(Policy = "overtime.self")]
    public async Task<ApiResponse<OvertimeRequestDto>> Cancel(int id)
        => await _mediator.Send(new CancelOvertimeCommand(id));

    /// <summary>
    /// Approves a pending request, with an optional comment.
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = "overtime.view")]
    public async Task<ApiResponse<OvertimeRequestDto>> Approve(int id, [FromBody] ReviewOvertimeRequest? body)
        => await _mediator.Send(new ReviewOvertimeCommand(id, true, body?.Comments));

    /// <summary>
    /// Rejects a pending request with a reason.
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = "overtime.view")]
    public async Task<ApiResponse<OvertimeRequestDto>> Reject(int id, [FromBody] ReviewOvertimeRequest? body)
        => await _mediator.Send(new ReviewOvertimeCommand(id, false, body?.Comments));
}
