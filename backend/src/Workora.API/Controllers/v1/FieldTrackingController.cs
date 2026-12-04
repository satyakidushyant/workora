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
/// Field work: employees with <c>field.track</c> check in and out of client visits and share their location; <c>field.view</c>
/// shows a manager their direct reports' locations, routes and visits, and <c>field.manage</c> shows everyone's in the company.
/// Visits and locations are always the signed-in employee's own; kilometres are worked out by the server.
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

    #region My field work

    /// <summary>
    /// Gets the signed-in employee's field day: visits, the open visit (even from an earlier day), route and kilometres.
    /// </summary>
    /// <param name="date">The day; today (India time) when empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The day.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldDayDto>> GetMyDay([FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyFieldDayQuery(date), cancellationToken);

    /// <summary>
    /// Checks the signed-in employee in at a client, where they are now. Refused while another visit is open.
    /// </summary>
    /// <param name="command">Client, purpose, location, its accuracy in metres and an optional address.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The visit, with the kilometres travelled since the last check-out today.</returns>
    [HttpPost("visits")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> CheckIn([FromBody] CheckInCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Checks the signed-in employee out of their open visit.
    /// </summary>
    /// <param name="id">The visit id.</param>
    /// <param name="request">Notes and, when the phone gave one, the location.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The closed visit.</returns>
    [HttpPost("visits/{id:int}/check-out")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> CheckOut(int id, [FromBody] CheckOutRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CheckOutCommand(id, request.Notes, request.Latitude, request.Longitude), cancellationToken);

    /// <summary>
    /// Stores up to 100 locations from the signed-in employee's phone. Locations older than 24 hours or ahead of the server's clock
    /// are skipped.
    /// </summary>
    /// <param name="command">The locations, each with an optional time, accuracy and battery level.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many were stored and skipped.</returns>
    [HttpPost("pings")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldPingResultDto>> RecordPings([FromBody] RecordPingsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Team field work

    /// <summary>
    /// Gets everyone the caller may see who checked in or shared a location on a day, with where they were last seen, whether they
    /// are online (seen in the last 15 minutes), their open visit and kilometres.
    /// </summary>
    /// <param name="date">The day; today (India time) when empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The board.</returns>
    [HttpGet("board")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<FieldBoardDto>> GetBoard([FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFieldBoardQuery(date), cancellationToken);

    /// <summary>
    /// Gets one person's field day, when the caller may see them.
    /// </summary>
    /// <param name="employeeId">The employee.</param>
    /// <param name="date">The day; today (India time) when empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The day.</returns>
    [HttpGet("days/{employeeId:int}")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<FieldDayDto>> GetDay(int employeeId, [FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFieldDayQuery(employeeId, date), cancellationToken);

    /// <summary>
    /// Gets a page of visits checked in between two dates (at most 92 days), newest first, with the kilometres of every match.
    /// </summary>
    /// <param name="query">From, to, employee, search (client, purpose, name or code), page and page size (at most 100).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The visits.</returns>
    [HttpGet("visits")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<FieldVisitPageDto>> GetVisits([FromQuery] GetFieldVisitsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    #endregion
}
