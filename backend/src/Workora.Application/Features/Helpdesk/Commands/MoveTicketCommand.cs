using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>Moves a ticket; resolving needs the resolution, reopening a reason.</summary>
public record MoveTicketCommand(Guid Id, TicketMove Move, string? Comment) : IRequest<ApiResponse<TicketDetailDto>>;
