using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>
/// Query to retrieve upcoming scheduled leaves for the dashboard widget.
/// </summary>
public record GetUpcomingLeavesQuery(
    Guid? CompanyId = null,
    int DaysAhead = 7) : IRequest<ApiResponse<IReadOnlyList<UpcomingLeaveDto>>>;
