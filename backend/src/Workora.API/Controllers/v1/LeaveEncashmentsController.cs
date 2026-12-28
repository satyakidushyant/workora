using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Leave encashment: employees ask to be paid for unused leave, HR decides, payroll pays.</summary>
[ApiController]
[Route("api/v1/leave/encashments")]
[RequiresModule(ModuleCodes.LeaveManagement)]
public class LeaveEncashmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Creates the controller.</summary>
    public LeaveEncashmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Encashments
    /// <summary>Encashment requests the caller sees: the company's for HR (<c>leave.manage</c>), their own otherwise.</summary>
    /// <param name="status">Only requests in this status.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveEncashmentListDto>> GetList([FromQuery] LeaveEncashmentStatus? status, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveEncashmentsQuery(status), cancellationToken);

    /// <summary>The caller's leave that can be encashed this year, how many days they may encash now and what a day pays.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("options")]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveEncashmentOptionsDto>> GetOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLeaveEncashmentOptionsQuery(), cancellationToken);

    /// <summary>The signed-in employee asks to encash days of a leave type.</summary>
    /// <param name="command">Leave type, days and optional reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveEncashmentDto>> Ask([FromBody] AskLeaveEncashmentCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>HR approves a pending request; it is paid with the next payroll.</summary>
    /// <param name="id">The request.</param>
    /// <param name="body">Optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveEncashmentDto>> Approve(Guid id, [FromBody] LeaveEncashmentNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApproveLeaveEncashmentCommand(id, body?.Note), cancellationToken);

    /// <summary>HR rejects a pending request; the days go back to the balance.</summary>
    /// <param name="id">The request.</param>
    /// <param name="body">Optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Leave.Manage)]
    public async Task<ApiResponse<LeaveEncashmentDto>> Reject(Guid id, [FromBody] LeaveEncashmentNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RejectLeaveEncashmentCommand(id, body?.Note), cancellationToken);

    /// <summary>The employee withdraws their pending request.</summary>
    /// <param name="id">The request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Leave.Apply)]
    public async Task<ApiResponse<LeaveEncashmentDto>> Cancel(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelLeaveEncashmentCommand(id), cancellationToken);
    #endregion
}
