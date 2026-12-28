using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.SalaryRevisions.Commands;
using Workora.Application.Features.SalaryRevisions.DTOs;
using Workora.Application.Features.SalaryRevisions.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Salary revisions of the active company: a manager proposes, HR reviews, finance approves, and the new salary applies from its date.
/// </summary>
[ApiController]
[Route("api/v1/salary-revisions")]
[RequiresModule(ModuleCodes.SalaryRevision)]
public class SalaryRevisionsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="SalaryRevisionsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public SalaryRevisionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Salary revisions
    /// <summary>
    /// Lists the revisions the caller sees (HR and finance: all; a manager: their direct reports' and their own proposals), newest first.
    /// </summary>
    /// <param name="status">Only revisions in this state.</param>
    /// <param name="employeeId">Only this employee's revisions.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revisions, what the caller may do with each and how many wait for HR and for finance.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Salary.Propose)]
    public async Task<ApiResponse<SalaryRevisionListDto>> GetRevisions([FromQuery] SalaryRevisionStatus? status = null,
        [FromQuery] Guid? employeeId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSalaryRevisionsQuery(status, employeeId), cancellationToken);

    /// <summary>
    /// The employees the caller may propose a revision for, with today's salary, the company's salary structures and the earliest date allowed.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>What the propose form needs.</returns>
    [HttpGet("options")]
    [Authorize(Policy = PolicyNames.Salary.Propose)]
    public async Task<ApiResponse<SalaryRevisionOptionsDto>> GetOptions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetSalaryRevisionOptionsQuery(), cancellationToken);

    /// <summary>
    /// Proposes a revision: a percentage or an amount, from a date (in the past while that month's payroll is not approved), optionally with
    /// another salary structure. HR's own proposals go straight to finance.
    /// </summary>
    /// <param name="command">The employee, the change, the date and the reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The proposed revision.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Salary.Propose)]
    public async Task<ApiResponse<SalaryRevisionDto>> Propose([FromBody] ProposeSalaryRevisionCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// HR sends a revision on to finance.
    /// </summary>
    /// <param name="id">The revision ID.</param>
    /// <param name="body">An optional note for finance.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revision.</returns>
    [HttpPost("{id:guid}/forward")]
    [Authorize(Policy = PolicyNames.Salary.Review)]
    public async Task<ApiResponse<SalaryRevisionDto>> Forward(Guid id, [FromBody] SalaryRevisionNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ForwardSalaryRevisionCommand(id, body?.Note), cancellationToken);

    /// <summary>
    /// Finance approves a revision: the salary in force ends the day before its date and the new one starts.
    /// </summary>
    /// <param name="id">The revision ID.</param>
    /// <param name="body">An optional note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revision.</returns>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Salary.Manage)]
    public async Task<ApiResponse<SalaryRevisionDto>> Approve(Guid id, [FromBody] SalaryRevisionNoteRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApproveSalaryRevisionCommand(id, body?.Note), cancellationToken);

    /// <summary>
    /// HR (while it waits for HR) or finance (while it waits for finance) rejects a revision.
    /// </summary>
    /// <param name="id">The revision ID.</param>
    /// <param name="body">The reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revision.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Salary.Propose)]
    public async Task<ApiResponse<SalaryRevisionDto>> Reject(Guid id, [FromBody] SalaryRevisionRejectRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RejectSalaryRevisionCommand(id, body.Reason), cancellationToken);

    /// <summary>
    /// The proposer withdraws a revision still waiting for a decision.
    /// </summary>
    /// <param name="id">The revision ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revision.</returns>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Salary.Propose)]
    public async Task<ApiResponse<SalaryRevisionDto>> Cancel(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CancelSalaryRevisionCommand(id), cancellationToken);
    #endregion
}
