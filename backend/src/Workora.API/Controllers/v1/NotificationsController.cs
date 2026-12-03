using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Notifications.Commands;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Application.Features.Notifications.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for user inbox notifications and unread counters.
/// </summary>
[ApiController]
[Route("api/v1/notifications")]
[RequiresModule(ModuleCodes.Notifications)]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Notifications
    /// <summary>
    /// Gets a paginated list of notifications for the authenticated user.
    /// </summary>
    /// <param name="query">Pagination and read status filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of notifications.</returns>
    [HttpGet]
    public async Task<ApiResponse<PagedResponse<NotificationDto>>> GetNotifications([FromQuery] GetNotificationsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the count of unread notifications for the user's top-bar badge.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The unread count.</returns>
    [HttpGet("unread-count")]
    public async Task<ApiResponse<UnreadNotificationCountDto>> GetUnreadCount(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetUnreadNotificationsCountQuery(), cancellationToken);

    /// <summary>
    /// Marks a specific notification as read.
    /// </summary>
    /// <param name="id">The notification ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("{id:int}/read")]
    public async Task<ApiResponse<bool>> MarkRead(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MarkNotificationReadCommand(id), cancellationToken);

    /// <summary>
    /// Marks all notifications as read for the authenticated user.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("read-all")]
    public async Task<ApiResponse<bool>> MarkAllRead(CancellationToken cancellationToken = default)
        => await _mediator.Send(new MarkAllNotificationsReadCommand(), cancellationToken);

    #endregion
}
