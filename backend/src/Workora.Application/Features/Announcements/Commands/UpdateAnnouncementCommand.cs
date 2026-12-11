using MediatR;
using Workora.Application.Features.Announcements.Common;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Commands;

/// <summary>Changes an announcement of the active company.</summary>
/// <param name="Uuid">The announcement.</param>
/// <param name="Title">The title.</param>
/// <param name="Body">The text.</param>
/// <param name="BranchId">The branch, or null for the whole company.</param>
/// <param name="StartsOn">The first day it is shown.</param>
/// <param name="EndsOn">The last day it is shown, or null.</param>
/// <param name="IsPinned">Whether it is shown first.</param>
public sealed record UpdateAnnouncementCommand(Guid Uuid, string Title, string Body, Guid? BranchId, DateOnly StartsOn, DateOnly? EndsOn, bool IsPinned)
    : IRequest<ApiResponse<AnnouncementDto>>, IAnnouncementFields;
