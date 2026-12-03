using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.Helpdesk.Commands.AddTicketComment;
using Workora.Application.Features.Helpdesk.Commands.AssignTicket;
using Workora.Application.Features.Helpdesk.Commands.CloseTicket;
using Workora.Application.Features.Helpdesk.Commands.CreateTicket;
using Workora.Application.Features.Helpdesk.Commands.ResolveTicket;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Helpdesk.Queries.GetTicketById;
using Workora.Application.Features.Helpdesk.Queries.ListHelpdeskTickets;
using Workora.Application.Features.Helpdesk.Queries.ListMyTickets;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

using Workora.API.Filters;
using Workora.Shared.Constants;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing HR, payroll, and IT support helpdesk tickets.
/// </summary>
[ApiController]
[Route("api/v1/helpdesk")]
[RequiresModule(ModuleCodes.Helpdesk)]
public class HelpdeskController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpdeskController"/> class.
    /// </summary>
    public HelpdeskController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lists company support tickets with dynamic pagination and filtering options.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Helpdesk.View)]
    public async Task<ApiResponse<PagedResponse<HelpdeskTicketDto>>> GetTickets([FromQuery] ListHelpdeskTicketsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);


    /// <summary>
    /// Gets tickets raised by the currently authenticated employee.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ApiResponse<List<HelpdeskTicketDto>>> GetMyTickets(CancellationToken cancellationToken = default)
        => await _mediator.Send(new ListMyTicketsQuery(), cancellationToken);

    /// <summary>
    /// Gets specific ticket with conversation comments.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Helpdesk.View)]
    public async Task<ApiResponse<HelpdeskTicketDto>> GetTicketById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTicketByIdQuery(id), cancellationToken);

    /// <summary>
    /// Raises a new support ticket.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Helpdesk.Create)]
    public async Task<ApiResponse<HelpdeskTicketDto>> CreateTicket([FromBody] CreateTicketCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Assigns a ticket to a support agent.
    /// </summary>
    [HttpPatch("{id:int}/assign")]
    [Authorize(Policy = PolicyNames.Helpdesk.Manage)]
    public async Task<ApiResponse<HelpdeskTicketDto>> AssignTicket(int id, [FromBody] int assignedToEmployeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AssignTicketCommand(id, assignedToEmployeeId), cancellationToken);

    /// <summary>
    /// Resolves a ticket with explanation notes.
    /// </summary>
    [HttpPatch("{id:int}/resolve")]
    [Authorize(Policy = PolicyNames.Helpdesk.Manage)]
    public async Task<ApiResponse<HelpdeskTicketDto>> ResolveTicket(int id, [FromBody] ResolveTicketPayload payload, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ResolveTicketCommand(id, payload.ResolutionNotes), cancellationToken);

    /// <summary>
    /// Closes a resolved ticket.
    /// </summary>
    [HttpPatch("{id:int}/close")]
    [Authorize]
    public async Task<ApiResponse<HelpdeskTicketDto>> CloseTicket(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CloseTicketCommand(id), cancellationToken);

    /// <summary>
    /// Adds a comment or reply to the ticket thread.
    /// </summary>
    [HttpPost("{id:int}/comments")]
    [Authorize]
    public async Task<ApiResponse<TicketCommentDto>> AddComment(int id, [FromBody] AddCommentPayload payload, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddTicketCommentCommand(id, payload.UserId, payload.CommentText, payload.AttachmentUrl, payload.IsInternalOnly), cancellationToken);
}

/// <summary>
/// Payload for resolving a ticket.
/// </summary>
public record ResolveTicketPayload(string ResolutionNotes);

/// <summary>
/// Payload for posting a ticket comment.
/// </summary>
public record AddCommentPayload(int UserId, string CommentText, string? AttachmentUrl, bool IsInternalOnly);
