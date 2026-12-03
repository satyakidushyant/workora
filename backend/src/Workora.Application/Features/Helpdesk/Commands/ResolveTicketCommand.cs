using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>
/// Command to mark a helpdesk ticket as resolved with resolution notes.
/// </summary>
public record ResolveTicketCommand(int TicketId, string ResolutionNotes) : IRequest<ApiResponse<HelpdeskTicketDto>>;
