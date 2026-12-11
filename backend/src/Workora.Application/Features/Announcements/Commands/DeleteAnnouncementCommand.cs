using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Commands;

/// <summary>Deletes (soft) an announcement of the active company.</summary>
/// <param name="Uuid">The announcement.</param>
public sealed record DeleteAnnouncementCommand(Guid Uuid) : IRequest<ApiResponse<bool>>;
