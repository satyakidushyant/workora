using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Queries;

/// <summary>The caller's tickets: raised by them, or given to them to handle.</summary>
public record GetMyTicketsQuery(MyTicketsView View) : IRequest<ApiResponse<IReadOnlyList<TicketDto>>>;
