using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Queries.GetMyLeaveRequests;

/// <summary>
/// Query for the signed-in employee's own leave requests.
/// </summary>
public record GetMyLeaveRequestsQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<LeaveRequestDto>>>
{
    /// <summary>
    /// Optional status filter.
    /// </summary>
    public LeaveRequestStatus? Status { get; init; }
}
