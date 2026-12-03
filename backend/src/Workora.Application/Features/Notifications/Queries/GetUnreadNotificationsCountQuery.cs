using MediatR;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Queries;

/// <summary>
/// Query to count unread notifications for the authenticated user.
/// </summary>
public record GetUnreadNotificationsCountQuery : IRequest<ApiResponse<UnreadNotificationCountDto>>;
