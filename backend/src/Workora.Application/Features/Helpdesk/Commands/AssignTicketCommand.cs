using AutoMapper;
using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>
/// Command to assign a helpdesk ticket to a support staff member.
/// </summary>
public record AssignTicketCommand(int TicketId, int AssignedToEmployeeId) : IRequest<ApiResponse<HelpdeskTicketDto>>;
