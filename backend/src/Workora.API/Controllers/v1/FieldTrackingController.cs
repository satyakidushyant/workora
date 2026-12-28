using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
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
    private const long MaxFileRequestBytes = FieldLimits.PhotoMaxBytes + (1024 * 1024);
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
    [HttpPost("visits/{id:guid}/check-out")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> CheckOut(Guid id, [FromBody] CheckOutRequest request, CancellationToken cancellationToken = default)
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

    /// <summary>
    /// Adds the client's signature (in place of an earlier one) or a photo (up to 5) to the signed-in employee's visit, while it is
    /// open or on the day of its check-out (FR-27.2). The type is checked from the file's bytes.
    /// </summary>
    /// <param name="id">The visit id.</param>
    /// <param name="form">The file, its kind, who signed and where it was taken.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The visit with its signature and photos.</returns>
    [HttpPost("visits/{id:guid}/files")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileRequestBytes)]
    public async Task<ApiResponse<FieldVisitDto>> AddFile(Guid id, [FromForm] FieldVisitFileForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AddFieldVisitFileCommand(id, form.Kind, form.File.ToUploadedFile(), form.SignedBy, form.Latitude, form.Longitude),
            cancellationToken);

    /// <summary>
    /// Removes the signature or a photo from the signed-in employee's visit, while it may still be changed.
    /// </summary>
    /// <param name="id">The visit id.</param>
    /// <param name="fileId">The signature or photo.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The visit with its signature and photos.</returns>
    [HttpDelete("visits/{id:guid}/files/{fileId:guid}")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<FieldVisitDto>> DeleteFile(Guid id, Guid fileId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteFieldVisitFileCommand(id, fileId), cancellationToken);

    /// <summary>
    /// Opens a visit's signature or photo for the person on the visit, their manager (<c>field.view</c>) or <c>field.manage</c>.
    /// </summary>
    /// <param name="id">The visit id.</param>
    /// <param name="fileId">The signature or photo.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The image.</returns>
    [HttpGet("visits/{id:guid}/files/{fileId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Png, ContentTypes.Jpeg, ContentTypes.Webp)]
    public async Task<IActionResult> GetFile(Guid id, Guid fileId, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetFieldVisitFileQuery(id, fileId), cancellationToken));

    #endregion

    #region Team field work

    /// <summary>
    /// Gets everyone the caller may see who checked in or shared a location on a day, with their company, where they were last seen,
    /// whether they are online (seen in the last 15 minutes), their open visit and kilometres. The map uses the same rows. With
    /// <paramref name="allCompanies"/> it covers every company the caller may use (FR-27.4), each by the same rule as the active one.
    /// </summary>
    /// <param name="date">The day; today (India time) when empty.</param>
    /// <param name="allCompanies">True for every company the caller may use; false (the default) for the active company only.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The board.</returns>
    [HttpGet("board")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<FieldBoardDto>> GetBoard([FromQuery] DateOnly? date = null, [FromQuery] bool allCompanies = false, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFieldBoardQuery(date, allCompanies), cancellationToken);

    /// <summary>
    /// Gets one person's field day, when the caller may see them. The person may be in any company the caller may use, so a row of
    /// the all-companies board opens too; the caller's right to see them is worked out in the person's company.
    /// </summary>
    /// <param name="employeeId">The employee.</param>
    /// <param name="date">The day; today (India time) when empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The day.</returns>
    [HttpGet("days/{employeeId:guid}")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<FieldDayDto>> GetDay(Guid employeeId, [FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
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

    #region Travel allowance
    /// <summary>
    /// A month's travel allowance (FR-27.3): visits, kilometres to them and the allowance at the company's rate per km, for everyone in
    /// the company with field.manage or a manager's direct reports, with each person's claim.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The report.</returns>
    [HttpGet("travel-allowance")]
    [Authorize(Policy = PolicyNames.Field.View)]
    public async Task<ApiResponse<TravelAllowanceReportDto>> GetTravelAllowance([FromQuery] int year, [FromQuery] int month,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTravelAllowanceReportQuery(year, month), cancellationToken);

    /// <summary>
    /// The month's travel-allowance report as an Excel file.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("travel-allowance/export")]
    [Authorize(Policy = PolicyNames.Field.View)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Xlsx)]
    public async Task<IActionResult> ExportTravelAllowance([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new ExportTravelAllowanceQuery(year, month), cancellationToken));

    /// <summary>
    /// The signed-in employee's travel allowance for a month and whether they can claim it.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The month.</returns>
    [HttpGet("travel-allowance/mine")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<MyTravelAllowanceDto>> GetMyTravelAllowance([FromQuery] int year, [FromQuery] int month,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTravelAllowanceQuery(year, month), cancellationToken);

    /// <summary>
    /// Claims a finished month's travel allowance as an expense claim (category Travel), approved and paid like any other.
    /// </summary>
    /// <param name="command">The year and month.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The month with its claim.</returns>
    [HttpPost("travel-allowance/mine/claim")]
    [Authorize(Policy = PolicyNames.Field.Track)]
    public async Task<ApiResponse<MyTravelAllowanceDto>> ClaimMyTravelAllowance([FromBody] ClaimMyTravelAllowanceCommand command,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
