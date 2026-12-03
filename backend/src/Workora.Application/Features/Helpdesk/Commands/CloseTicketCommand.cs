using AutoMapper;
using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>
/// Command to close a resolved ticket.
/// </summary>
public record CloseTicketCommand(int TicketId) : IRequest<ApiResponse<HelpdeskTicketDto>>;
