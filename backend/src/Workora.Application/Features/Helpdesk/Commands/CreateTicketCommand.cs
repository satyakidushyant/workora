using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands;

/// <summary>Raises a ticket for the caller.</summary>
public record CreateTicketCommand : IRequest<ApiResponse<TicketDetailDto>>
{
    /// <summary>What it is about.</summary>
    public TicketCategory Category { get; init; }

    /// <summary>How urgent it is.</summary>
    public TicketPriority Priority { get; init; } = TicketPriority.Medium;

    /// <summary>Short subject.</summary>
    public string Subject { get; init; } = string.Empty;

    /// <summary>The problem.</summary>
    public string Description { get; init; } = string.Empty;
}
