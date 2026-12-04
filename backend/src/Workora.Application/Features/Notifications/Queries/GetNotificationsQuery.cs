using MediatR;
using Workora.Application.Features.Notifications.DTOs;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Notifications.Queries;

/// <summary>A page of the signed-in user's notifications, newest first.</summary>
public record GetNotificationsQuery : IRequest<ApiResponse<NotificationPageDto>>
{
    /// <summary>Only the ones not read yet.</summary>
    public bool UnreadOnly { get; init; }

    /// <summary>Page number, from 1.</summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>Page size, at most <see cref="NotificationLimits.MaxPageSize"/>.</summary>
    public int PageSize { get; init; } = NotificationLimits.DefaultPageSize;
}
