using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>Adds a reply, or an internal note for agents.</summary>
public record AddTicketCommentCommand(Guid Id, string Body, bool Internal) : IRequest<ApiResponse<TicketDetailDto>>;
