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
    /// <param name="mediator">The mediator instance.</param>
    public OvertimeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Overtime register
    /// <summary>
    /// The active company's overtime pay register for a month: approved overtime worked in the month by employee, what
    /// payroll paid for it and in which month, and what still waits for a payroll run.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the register.</returns>
    [HttpGet("register")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<OvertimeRegisterDto>> GetRegister([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOvertimeRegisterQuery(year, month), cancellationToken);

    /// <summary>
    /// The month's overtime pay register as a CSV file, one line per request with a total.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the file.</returns>
    [HttpGet("register/export")]
    [Authorize(Policy = PolicyNames.Payroll.View)]
    public async Task<ApiResponse<OvertimeRegisterFileDto>> ExportRegister([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ExportOvertimeRegisterQuery(year, month), cancellationToken);

    #endregion

    #region Overtime requests
    /// <summary>
    /// Lists requests the caller reviews (HR: everyone's; manager: direct reports'), with the total hours.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of overtime requests.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimePageDto>> GetList([FromQuery] GetOvertimeListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's requests.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's overtime requests.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<IReadOnlyList<OvertimeRequestDto>>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyOvertimeQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee asks for overtime on a day (an end time before the start means the next day).
    /// </summary>
    /// <param name="command">The day, hours and reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the overtime request.</returns>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<OvertimeRequestDto>> Create([FromBody] CreateOvertimeCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// The signed-in employee withdraws a pending request.
    /// </summary>
    /// <param name="id">The overtime request ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the overtime request.</returns>
    [HttpPost("me/{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Overtime.Self)]
    public async Task<ApiResponse<OvertimeRequestDto>> Cancel(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelOvertimeCommand(id), cancellationToken);

    /// <summary>
    /// Approves a pending request, with an optional comment.
    /// </summary>
    /// <param name="id">The overtime request ID.</param>
    /// <param name="body">The reviewer's remarks (optional).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the overtime request.</returns>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimeRequestDto>> Approve(Guid id, [FromBody] ReviewOvertimeRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewOvertimeCommand(id, true, body?.Comments), cancellationToken);

    /// <summary>
    /// Rejects a pending request with a reason.
    /// </summary>
    /// <param name="id">The overtime request ID.</param>
    /// <param name="body">The reviewer's remarks (optional).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the overtime request.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Overtime.View)]
    public async Task<ApiResponse<OvertimeRequestDto>> Reject(Guid id, [FromBody] ReviewOvertimeRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewOvertimeCommand(id, false, body?.Comments), cancellationToken);

    #endregion
}
