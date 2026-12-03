using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing field employees, live GPS tracking, and client visit logs.
/// </summary>
[ApiController]
[Route("api/v1/field")]
[RequiresModule(ModuleCodes.FieldTracking)]
public class FieldTrackingController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="FieldTrackingController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public FieldTrackingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Field tracking
    /// <summary>
    /// Gets real-time GPS locations of all active field agents.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the latest locations.</returns>
    [HttpGet("locations")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<List<LiveLocationDto>>> GetLiveLocations(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFieldLiveLocationsQuery(), cancellationToken);

    /// <summary>
    /// Gets visit history for a specific employee within a date range.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="fromDate">The first day (optional).</param>
    /// <param name="toDate">The last day (optional).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the visits.</returns>
    [HttpGet("visits/history/{employeeId:int}")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<List<FieldVisitDto>>> GetVisitHistory(int employeeId, [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeVisitHistoryQuery(employeeId, fromDate, toDate), cancellationToken);

    /// <summary>
    /// Gets distance traveled metrics for an employee.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    /// <param name="fromDate">The first day (optional).</param>
    /// <param name="toDate">The last day (optional).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the distance travelled.</returns>
    [HttpGet("reports/travel-km/{employeeId:int}")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<TravelDistanceSummaryDto>> GetTravelDistanceReport(int employeeId, [FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTravelDistanceReportQuery(employeeId, fromDate, toDate), cancellationToken);

    /// <summary>
    /// Records periodic GPS telemetry ping from mobile device.
    /// </summary>
    /// <param name="command">The location reading.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("ping-location")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<bool>> RecordGpsPing([FromBody] RecordLiveGpsPingCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Checks in at a client location.
    /// </summary>
    /// <param name="command">The location reading.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the visit.</returns>
    [HttpPost("visits/check-in")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> CheckInVisit([FromBody] CheckInClientVisitCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Checks out from a client location.
    /// </summary>
    /// <param name="command">The location reading.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the visit.</returns>
    [HttpPost("visits/check-out")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> CheckOutVisit([FromBody] CheckOutClientVisitCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
