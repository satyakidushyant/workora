using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>Changes a ticket's category and priority.</summary>
public record TriageTicketCommand(Guid Id, TicketCategory Category, TicketPriority Priority) : IRequest<ApiResponse<TicketDetailDto>>;
