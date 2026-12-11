using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Announcements.Commands;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Application.Features.Announcements.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Announcements: notices HR posts for the whole company or one branch, shown on the employee dashboard between their start and end
/// days. HR manages them with <c>announcements.manage</c>; anyone signed in to the company reads the current ones.
/// </summary>
[ApiController]
[Route("api/v1/announcements")]
[RequiresModule(ModuleCodes.Notifications)]
public class AnnouncementsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnnouncementsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public AnnouncementsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Announcements
    /// <summary>
    /// Lists the active company's announcements, past ones included, the latest start first.
    /// </summary>
    /// <param name="query">The page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A page of announcements.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Announcements.Manage)]
    public async Task<ApiResponse<PagedResponse<AnnouncementDto>>> GetAnnouncements([FromQuery] GetAnnouncementsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the announcements shown today to the signed-in person: company-wide ones and their branch's, pinned first, at most 10.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The current announcements.</returns>
    [HttpGet("current")]
    [Authorize]
    public async Task<ApiResponse<List<AnnouncementDto>>> GetCurrent(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCurrentAnnouncementsQuery(), cancellationToken);

    /// <summary>
    /// Posts an announcement for the whole company or one branch.
    /// </summary>
    /// <param name="body">Title, text, branch, start and end days and whether it is pinned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The announcement.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Announcements.Manage)]
    public async Task<ApiResponse<AnnouncementDto>> CreateAnnouncement([FromBody] AnnouncementRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateAnnouncementCommand(body.Title, body.Body, body.BranchId, body.StartsOn, body.EndsOn, body.IsPinned), cancellationToken);

    /// <summary>
    /// Changes an announcement.
    /// </summary>
    /// <param name="uuid">The announcement.</param>
    /// <param name="body">Title, text, branch, start and end days and whether it is pinned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed announcement.</returns>
    [HttpPut("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Announcements.Manage)]
    public async Task<ApiResponse<AnnouncementDto>> UpdateAnnouncement(Guid uuid, [FromBody] AnnouncementRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateAnnouncementCommand(uuid, body.Title, body.Body, body.BranchId, body.StartsOn, body.EndsOn, body.IsPinned), cancellationToken);

    /// <summary>
    /// Deletes an announcement; it is no longer shown or listed.
    /// </summary>
    /// <param name="uuid">The announcement.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when deleted.</returns>
    [HttpDelete("{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Announcements.Manage)]
    public async Task<ApiResponse<bool>> DeleteAnnouncement(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteAnnouncementCommand(uuid), cancellationToken);

    #endregion
}
