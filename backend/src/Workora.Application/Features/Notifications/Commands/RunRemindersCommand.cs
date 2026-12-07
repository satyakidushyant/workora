using MediatR;
using Workora.Application.Features.Notifications.Common;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Commands;

/// <summary>Sends the active company's due reminders now instead of waiting for the hourly run (each is still sent once).</summary>
public sealed record RunRemindersCommand : IRequest<ApiResponse<ReminderRunDto>>;
