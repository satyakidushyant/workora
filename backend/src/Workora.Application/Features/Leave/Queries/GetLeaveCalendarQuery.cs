using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Queries;

/// <summary>
/// Query to retrieve scheduled approved leaves for calendar visualization.
/// </summary>
public record GetLeaveCalendarQuery(
    DateOnly StartDate,
    DateOnly EndDate,
    Guid? DepartmentId = null,
    bool IncludePending = false) : IRequest<ApiResponse<IReadOnlyList<LeaveCalendarItemDto>>>;
