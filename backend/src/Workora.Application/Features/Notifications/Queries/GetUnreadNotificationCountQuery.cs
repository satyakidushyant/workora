using MediatR;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Queries;

/// <summary>How many notifications the signed-in user has not read.</summary>
public record GetUnreadNotificationCountQuery : IRequest<ApiResponse<UnreadNotificationCountDto>>;
