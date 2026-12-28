using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>Gives a ticket to an agent (empty: the caller takes it).</summary>
public record AssignTicketCommand(Guid Id, Guid? AssigneeId) : IRequest<ApiResponse<TicketDetailDto>>;
