using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for high-level executive dashboard summaries, departmental counts, attendance KPIs, upcoming leaves, and activity streams.
/// </summary>
[ApiController]
[Route("api/v1/dashboard")]
[RequiresModule(ModuleCodes.Reports)]
[Authorize(Policy = PolicyNames.Dashboard.View)]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Dashboard
    /// <summary>
    /// Gets the organization dashboard: the active company's figures and, for the owner, every company with seat usage.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The dashboard.</returns>
    [HttpGet("overview")]
    public async Task<ApiResponse<DashboardOverviewDto>> GetOverview(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDashboardOverviewQuery(), cancellationToken);

    /// <summary>
    /// Gets top-level company HRMS summary statistics.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Executive dashboard summary.</returns>
    [HttpGet("summary")]
    public async Task<ApiResponse<DashboardSummaryDto>> GetSummary([FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDashboardSummaryQuery(companyId), cancellationToken);

    /// <summary>
    /// Gets headcount distribution by department for visual donut / bar charts.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Headcount counts by department.</returns>
    [HttpGet("headcount-by-department")]
    public async Task<ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>> GetHeadcountByDepartment([FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHeadcountByDepartmentQuery(companyId), cancellationToken);

    /// <summary>
    /// Gets a stream of recent system-wide actions for the dashboard activity feed.
    /// </summary>
    /// <param name="limit">Number of activity items to retrieve (default: 10).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Recent activity list.</returns>
    [HttpGet("recent-activities")]
    public async Task<ApiResponse<IReadOnlyList<RecentActivityDto>>> GetRecentActivities([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetRecentActivitiesQuery(limit), cancellationToken);

    /// <summary>
    /// Gets upcoming approved leaves for the next 7 days.
    /// </summary>
    /// <param name="companyId">Company (defaults to the active one).</param>
    /// <param name="daysAhead">How many days ahead to look (default: 7).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Upcoming leaves list.</returns>
    [HttpGet("upcoming-leaves")]
    public async Task<ApiResponse<IReadOnlyList<UpcomingLeaveDto>>> GetUpcomingLeaves([FromQuery] Guid? companyId = null, [FromQuery] int daysAhead = 7, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetUpcomingLeavesQuery(companyId, daysAhead), cancellationToken);

    /// <summary>
    /// Gets real-time attendance KPIs for today.
    /// </summary>
    /// <param name="companyId">The optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Today's attendance metrics.</returns>
    [HttpGet("attendance-today")]
    public async Task<ApiResponse<TodayAttendanceDashboardDto>> GetTodayAttendance([FromQuery] Guid? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTodayAttendanceDashboardQuery(companyId), cancellationToken);

    #endregion
}
