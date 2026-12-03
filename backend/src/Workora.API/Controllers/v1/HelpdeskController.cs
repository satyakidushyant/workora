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

    /// <summary>Initializes a new instance of the <see cref="HelpdeskController"/> class.</summary>
    public HelpdeskController(IMediator mediator) => _mediator = mediator;

    /// <summary>The company's ticket queue with unassigned, open and with-me counts.</summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Helpdesk.Manage)]
    public async Task<ApiResponse<TicketPageDto>> GetQueue([FromQuery] GetTicketQueueQuery query, CancellationToken cancellationToken = default) => await _mediator.Send(query, cancellationToken);

    /// <summary>The caller's tickets: raised by them (<c>view=1</c>) or given to them to handle (<c>view=2</c>).</summary>
    [HttpGet("me")]
    public async Task<ApiResponse<IReadOnlyList<TicketDto>>> GetMine([FromQuery] MyTicketsView view = MyTicketsView.Raised, CancellationToken cancellationToken = default) => await _mediator.Send(new GetMyTicketsQuery(view), cancellationToken);

    /// <summary>A ticket with its thread (internal notes only for those handling it).</summary>
    [HttpGet("{id:int}")]
    public async Task<ApiResponse<TicketDetailDto>> Get(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new GetTicketQuery(id), cancellationToken);

    /// <summary>Raises a ticket for the caller.</summary>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Helpdesk.Create)]
    public async Task<ApiResponse<TicketDetailDto>> Create([FromBody] CreateTicketCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command, cancellationToken);

    /// <summary>Changes the category and priority.</summary>
    [HttpPut("{id:int}")]
    public async Task<ApiResponse<TicketDetailDto>> Triage(int id, [FromBody] TriageTicketRequest body, CancellationToken cancellationToken = default) => await _mediator.Send(new TriageTicketCommand(id, body.Category, body.Priority), cancellationToken);

    /// <summary>Gives the ticket to an agent; without an agent the caller takes it.</summary>
    [HttpPost("{id:int}/assign")]
    public async Task<ApiResponse<TicketDetailDto>> Assign(int id, [FromBody] AssignTicketRequest? body, CancellationToken cancellationToken = default) => await _mediator.Send(new AssignTicketCommand(id, body?.AssigneeId), cancellationToken);

    /// <summary>Adds a reply, or an internal note for agents.</summary>
    [HttpPost("{id:int}/comments")]
    public async Task<ApiResponse<TicketDetailDto>> Comment(int id, [FromBody] AddTicketCommentRequest body, CancellationToken cancellationToken = default) => await _mediator.Send(new AddTicketCommentCommand(id, body.Body, body.Internal), cancellationToken);

    /// <summary>The agent starts work.</summary>
    [HttpPost("{id:int}/start")]
    public async Task<ApiResponse<TicketDetailDto>> Start(int id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default) => await Move(id, TicketMove.Start, body, cancellationToken);

    /// <summary>Resolves the ticket (the resolution is required).</summary>
    [HttpPost("{id:int}/resolve")]
    public async Task<ApiResponse<TicketDetailDto>> Resolve(int id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default) => await Move(id, TicketMove.Resolve, body, cancellationToken);

    /// <summary>The employee reopens a resolved ticket (a reason is required).</summary>
    [HttpPost("{id:int}/reopen")]
    public async Task<ApiResponse<TicketDetailDto>> Reopen(int id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default) => await Move(id, TicketMove.Reopen, body, cancellationToken);

    /// <summary>Closes a resolved ticket, or withdraws an open one (the employee).</summary>
    [HttpPost("{id:int}/close")]
    public async Task<ApiResponse<TicketDetailDto>> Close(int id, [FromBody] TicketMoveRequest? body, CancellationToken cancellationToken = default) => await Move(id, TicketMove.Close, body, cancellationToken);

    private async Task<ApiResponse<TicketDetailDto>> Move(int id, TicketMove move, TicketMoveRequest? body, CancellationToken cancellationToken) =>
        await _mediator.Send(new MoveTicketCommand(id, move, body?.Comment), cancellationToken);
}
