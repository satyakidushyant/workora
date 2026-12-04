using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Commands;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Application.Features.Notifications.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Handlers;

/// <summary>Handler for reading the signed-in user's notifications and marking them read.</summary>
public class NotificationHandlers :
    IRequestHandler<GetNotificationsQuery, ApiResponse<NotificationPageDto>>,
    IRequestHandler<GetUnreadNotificationCountQuery, ApiResponse<UnreadNotificationCountDto>>,
    IRequestHandler<MarkNotificationReadCommand, ApiResponse<bool>>,
    IRequestHandler<MarkAllNotificationsReadCommand, ApiResponse<bool>>
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public NotificationHandlers(INotificationRepository notifications, IUserRepository users, ICurrentUserService currentUser,
        IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _notifications = notifications;
        _users = users;
        _currentUser = currentUser;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <summary>The signed-in user's id, or null when the token names no user of this tenant.</summary>
    private async Task<int?> MeAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue) return null;
        var user = await _users.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken);
        return user?.Id;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<NotificationPageDto>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
    {
        var me = await MeAsync(cancellationToken);
        if (me == null) return ApiResponse<NotificationPageDto>.Fail(CommonMessages.Unauthorized);

        var items = await _notifications.GetUserNotificationsPagedAsync(me.Value, request.PageNumber, request.PageSize, request.UnreadOnly, cancellationToken);
        var total = await _notifications.GetUserNotificationsCountAsync(me.Value, request.UnreadOnly, cancellationToken);
        var unread = request.UnreadOnly ? total : await _notifications.GetUserNotificationsCountAsync(me.Value, true, cancellationToken);
        return ApiResponse<NotificationPageDto>.Success(new NotificationPageDto(
            items.Select(NotificationDto.From).ToList(), total, request.PageNumber, request.PageSize, unread));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UnreadNotificationCountDto>> Handle(GetUnreadNotificationCountQuery request, CancellationToken cancellationToken)
    {
        var me = await MeAsync(cancellationToken);
        if (me == null) return ApiResponse<UnreadNotificationCountDto>.Fail(CommonMessages.Unauthorized);
        var unread = await _notifications.GetUserNotificationsCountAsync(me.Value, true, cancellationToken);
        return ApiResponse<UnreadNotificationCountDto>.Success(new UnreadNotificationCountDto(unread));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        var me = await MeAsync(cancellationToken);
        if (me == null) return ApiResponse<bool>.Fail(CommonMessages.Unauthorized);

        // Someone else's notification reads as not found.
        var notification = await _notifications.GetForUserAsync(request.Id, me.Value, cancellationToken);
        if (notification == null) return ApiResponse<bool>.Fail(NotificationMessages.NotFound);

        notification.MarkAsRead(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, NotificationMessages.MarkedRead);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
    {
        var me = await MeAsync(cancellationToken);
        if (me == null) return ApiResponse<bool>.Fail(CommonMessages.Unauthorized);
        await _notifications.MarkAllAsReadAsync(me.Value, _clock.UtcNow, cancellationToken);
        return ApiResponse<bool>.Success(true, NotificationMessages.AllNotificationsMarkedRead);
    }
}
