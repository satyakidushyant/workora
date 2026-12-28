using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Queries;

/// <summary>A ticket with its thread.</summary>
public record GetTicketQuery(Guid Id) : IRequest<ApiResponse<TicketDetailDto>>;
