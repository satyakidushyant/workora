using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Commands;

/// <summary>Marks one of the signed-in user's notifications as read.</summary>
public record MarkNotificationReadCommand(Guid Id) : IRequest<ApiResponse<bool>>;
