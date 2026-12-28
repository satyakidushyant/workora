using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Queries;

/// <summary>The company's ticket queue (agents).</summary>
public record GetTicketQueueQuery : PagedQueryBase, IRequest<ApiResponse<TicketPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public Guid? CompanyId { get; init; }

    /// <summary>One status.</summary>
    public TicketStatus? Status { get; init; }

    /// <summary>Only tickets someone still has to act on (ignored when Status is set).</summary>
    public bool OpenOnly { get; init; }

    /// <summary>Only tickets nobody has taken.</summary>
    public bool UnassignedOnly { get; init; }

    /// <summary>Only tickets with the caller.</summary>
    public bool MineOnly { get; init; }

    /// <summary>One category.</summary>
    public TicketCategory? Category { get; init; }

    /// <summary>One priority.</summary>
    public TicketPriority? Priority { get; init; }

    /// <summary>One agent.</summary>
    public Guid? AssigneeId { get; init; }
}
