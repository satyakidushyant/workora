using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Helpdesk.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Helpdesk: employees raise HR, payroll and IT tickets; agents work the queue.</summary>
[ApiController]
[Route("api/v1/helpdesk/tickets")]
[RequiresModule(ModuleCodes.Helpdesk)]
[Authorize(Policy = PolicyNames.Helpdesk.View)]
public class HelpdeskController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpdeskController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public HelpdeskController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Tickets
    /// <summary>
    /// The company's ticket queue with unassigned, open and with-me counts.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of tickets and the counts.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Helpdesk.Manage)]
    public async Task<ApiResponse<TicketPageDto>> GetQueue([FromQuery] GetTicketQueueQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// The caller's tickets: raised by them (<c>view=1</c>) or given to them to handle (<c>view=2</c>).
    /// </summary>
    /// <param name="view">Raised by the caller (1) or given to them to handle (2).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's tickets.</returns>
    [HttpGet("me")]
    public async Task<ApiResponse<IReadOnlyList<TicketDto>>> GetMine([FromQuery] MyTicketsView view = MyTicketsView.Raised, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTicketsQuery(view), cancellationToken);

    /// <summary>
    /// A ticket with its thread (internal notes only for those handling it).
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpGet("{id:guid}")]
    public async Task<ApiResponse<TicketDetailDto>> Get(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTicketQuery(id), cancellationToken);

    /// <summary>
    /// Raises a ticket for the caller.
    /// </summary>
    /// <param name="command">The category, priority, subject and description.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Helpdesk.Create)]
    public async Task<ApiResponse<TicketDetailDto>> Create([FromBody] CreateTicketCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes the category and priority.
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The new category and priority.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPut("{id:guid}")]
    public async Task<ApiResponse<TicketDetailDto>> Triage(Guid id, [FromBody] TriageTicketRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new TriageTicketCommand(id, body.Category, body.Priority), cancellationToken);

    /// <summary>
    /// Gives the ticket to an agent; without an agent the caller takes it.
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The agent, or empty to take the ticket.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/assign")]
    public async Task<ApiResponse<TicketDetailDto>> Assign(Guid id, [FromBody] AssignTicketRequest? body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AssignTicketCommand(id, body?.AssigneeId), cancellationToken);

    /// <summary>
    /// Adds a reply, or an internal note for agents.
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The text, and whether it is an internal note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/comments")]
    public async Task<ApiResponse<TicketDetailDto>> Comment(Guid id, [FromBody] AddTicketCommentRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddTicketCommentCommand(id, body.Body, body.Internal), cancellationToken);

    /// <summary>
    /// The agent starts work.
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The request body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/start")]
    public async Task<ApiResponse<TicketDetailDto>> Start(Guid id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TicketMove.Start, body, cancellationToken);

    /// <summary>
    /// Resolves the ticket (the resolution is required).
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The request body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/resolve")]
    public async Task<ApiResponse<TicketDetailDto>> Resolve(Guid id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TicketMove.Resolve, body, cancellationToken);

    /// <summary>
    /// The employee reopens a resolved ticket (a reason is required).
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The request body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/reopen")]
    public async Task<ApiResponse<TicketDetailDto>> Reopen(Guid id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TicketMove.Reopen, body, cancellationToken);

    /// <summary>
    /// Closes a resolved ticket, or withdraws an open one (the employee).
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="body">The request body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the ticket and its thread.</returns>
    [HttpPost("{id:guid}/close")]
    public async Task<ApiResponse<TicketDetailDto>> Close(Guid id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default)
        => await Move(id, TicketMove.Close, body, cancellationToken);

    #endregion

    #region Helpers
    /// <summary>
    /// Sends a move on a ticket.
    /// </summary>
    /// <param name="id">The ticket ID.</param>
    /// <param name="move">The move to make.</param>
    /// <param name="body">The request body.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    private async Task<ApiResponse<TicketDetailDto>> Move(Guid id, TicketMove move, TicketMoveRequest? body, CancellationToken cancellationToken)
        => await _mediator.Send(new MoveTicketCommand(id, move, body?.Comment), cancellationToken);

    #endregion
}
