using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Queries;

/// <summary>A ticket with its thread.</summary>
public record GetTicketQuery(int Id) : IRequest<ApiResponse<TicketDetailDto>>;
