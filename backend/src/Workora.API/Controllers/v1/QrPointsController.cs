using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Application.Features.QrPoints.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// QR points: gate screens that show a code changing every 30 seconds, which employees scan with their phone to check in and out
/// (FR-17.6). HR manages them here; the screen itself calls <c>display/code</c> with its display key and nobody signs in on it.
/// </summary>
[ApiController]
[Route("api/v1/qr-points")]
[RequiresModule(ModuleCodes.Attendance)]
public class QrPointsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="QrPointsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public QrPointsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region QR points
    /// <summary>
    /// Lists the active company's QR points with their branch and latest scan.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The points, by name.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<List<QrPointDto>>> GetPoints(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetQrPointsQuery(), cancellationToken);

    /// <summary>
    /// Adds a QR point and returns its display key, which is shown only this once.
    /// </summary>
    /// <param name="body">The name and optional branch.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point and its display key.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<IssuedQrPointKeyDto>> CreatePoint([FromBody] QrPointRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateQrPointCommand(body.Name, body.BranchId), cancellationToken);

    /// <summary>
    /// Changes a QR point's name and branch.
    /// </summary>
    /// <param name="uuid">The point.</param>
    /// <param name="body">The name and optional branch.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed point.</returns>
    [HttpPut("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<QrPointDto>> UpdatePoint(Guid uuid, [FromBody] QrPointRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateQrPointCommand(uuid, body.Name, body.BranchId), cancellationToken);

    /// <summary>
    /// Makes a new display link; the old link and every code it showed stop working.
    /// </summary>
    /// <param name="uuid">The point.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point and its new display key, shown only this once.</returns>
    [HttpPost("{uuid:guid}/new-link")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<IssuedQrPointKeyDto>> NewLink(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RenewQrPointLinkCommand(uuid), cancellationToken);

    /// <summary>
    /// Turns a QR point off: its screen shows no code and its codes are refused.
    /// </summary>
    /// <param name="uuid">The point.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point.</returns>
    [HttpPost("{uuid:guid}/deactivate")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<QrPointDto>> Deactivate(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetQrPointActiveCommand(uuid, false), cancellationToken);

    /// <summary>
    /// Turns a QR point back on.
    /// </summary>
    /// <param name="uuid">The point.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point.</returns>
    [HttpPost("{uuid:guid}/activate")]
    [Authorize(Policy = PolicyNames.Attendance.Manage)]
    public async Task<ApiResponse<QrPointDto>> Activate(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetQrPointActiveCommand(uuid, true), cancellationToken);

    #endregion

    #region Display
    /// <summary>
    /// Gets the code a gate screen shows now. The screen sends its display key in the <c>X-QR-Point-Key</c> header, not a sign-in;
    /// the key says which organization and company it belongs to. Refused when the key is wrong, the point is off or the organization
    /// cannot take check-ins. The anonymous rate limit applies.
    /// </summary>
    /// <param name="key">The display key.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The point, its company, the code, when it changes and when to ask again.</returns>
    [HttpGet("display/code")]
    [AllowAnonymous]
    public async Task<ApiResponse<QrDisplayCodeDto>> GetDisplayCode([FromHeader(Name = QrPointLimits.KeyHeader)] string? key, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetQrDisplayCodeQuery(key), cancellationToken);

    #endregion
}
