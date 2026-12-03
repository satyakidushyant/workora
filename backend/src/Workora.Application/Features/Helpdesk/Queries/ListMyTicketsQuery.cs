using AutoMapper;
using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Queries;

/// <summary>
/// Query to list tickets raised by the currently authenticated employee.
/// </summary>
public record ListMyTicketsQuery : IRequest<ApiResponse<List<HelpdeskTicketDto>>>;
