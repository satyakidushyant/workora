using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Commands;

/// <summary>
/// Command to mark a notification as read.
/// </summary>
public record MarkNotificationReadCommand(int Id) : IRequest<ApiResponse<bool>>;
