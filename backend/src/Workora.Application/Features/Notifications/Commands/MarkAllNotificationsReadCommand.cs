using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Commands;

/// <summary>Marks all of the signed-in user's notifications as read.</summary>
public record MarkAllNotificationsReadCommand : IRequest<ApiResponse<bool>>;
