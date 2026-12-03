using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Commands;

/// <summary>
/// Command to mark all notifications as read for the authenticated user.
/// </summary>
public record MarkAllNotificationsReadCommand : IRequest<ApiResponse<bool>>;
