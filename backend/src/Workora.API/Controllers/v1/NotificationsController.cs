using Microsoft.AspNetCore.Authorization;
using Workora.Application.Features.Push.Commands;
using Workora.Application.Features.Push.DTOs;
using Workora.Application.Features.Push.Queries;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Notifications.Commands;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Application.Features.Notifications.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The signed-in user's in-app notifications: what happened to their leave, payslips, claims, tasks, tickets and documents,
/// and what is waiting for them to act on. Every user sees only their own.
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
    /// Gets a page of the signed-in user's notifications, newest first, with the unread count.
    /// </summary>
    /// <param name="query">Page number, page size (at most 50) and whether to list only unread ones.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of notifications and the unread count.</returns>
    [HttpGet]
    public async Task<ApiResponse<NotificationPageDto>> GetNotifications([FromQuery] GetNotificationsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets how many notifications the signed-in user has not read, for the top-bar badge.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The unread count.</returns>
    [HttpGet("unread-count")]
    public async Task<ApiResponse<UnreadNotificationCountDto>> GetUnreadCount(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetUnreadNotificationCountQuery(), cancellationToken);

    /// <summary>
    /// Marks one of the signed-in user's notifications as read. Another user's notification is reported as not found.
    /// </summary>
    /// <param name="id">The notification id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when it is marked read.</returns>
    [HttpPatch("{id:guid}/read")]
    public async Task<ApiResponse<bool>> MarkRead(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MarkNotificationReadCommand(id), cancellationToken);

    /// <summary>
    /// Marks all of the signed-in user's notifications as read.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when they are marked read.</returns>
    [HttpPatch("read-all")]
    public async Task<ApiResponse<bool>> MarkAllRead(CancellationToken cancellationToken = default)
        => await _mediator.Send(new MarkAllNotificationsReadCommand(), cancellationToken);

    #endregion

    #region Push

    /// <summary>Whether push notifications can be used here, and the key browsers subscribe with (FR-37.2).</summary>
    [HttpGet("push/config")]
    public async Task<ApiResponse<PushConfigDto>> GetPushConfig(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPushConfigQuery(), cancellationToken);

    /// <summary>The devices the signed-in person gets push notifications on.</summary>
    [HttpGet("push/devices")]
    public async Task<ApiResponse<IReadOnlyList<PushDeviceDto>>> GetPushDevices(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyPushDevicesQuery(), cancellationToken);

    /// <summary>Turns push notifications on for this browser (its PushSubscription: endpoint and keys).</summary>
    [HttpPost("push/devices")]
    public async Task<ApiResponse<PushDeviceDto>> SubscribePush([FromBody] SubscribePushCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>Turns push notifications off for one of the person's devices.</summary>
    [HttpDelete("push/devices/{id:guid}")]
    public async Task<ApiResponse<bool>> RemovePushDevice(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RemovePushDeviceCommand(id), cancellationToken);

    /// <summary>Turns push notifications off for the browser with this push address.</summary>
    [HttpPost("push/unsubscribe")]
    public async Task<ApiResponse<bool>> UnsubscribePush([FromBody] UnsubscribePushCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>Sends a test notification to the person's devices.</summary>
    [HttpPost("push/test")]
    public async Task<ApiResponse<int>> SendTestPush(CancellationToken cancellationToken = default)
        => await _mediator.Send(new SendTestPushCommand(), cancellationToken);

    #endregion

    #region Reminders

    /// <summary>
    /// Sends the active company's due reminders now (missed punches of yesterday, expiring documents); they also go out every hour from
    /// 9:00 India time, and each is sent once.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many reminders were sent.</returns>
    [HttpPost("reminders/run")]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<ReminderRunDto>> RunReminders(CancellationToken cancellationToken = default)
        => await _mediator.Send(new RunRemindersCommand(), cancellationToken);

    #endregion
}
