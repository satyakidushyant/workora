using MediatR;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Queries;

/// <summary>
/// The announcements current today for the signed-in person: company-wide ones and their own branch's (company-wide only without an
/// employee record), pinned first, then the latest start, at most <c>AnnouncementLimits.MaxCurrent</c>.
/// </summary>
public sealed record GetCurrentAnnouncementsQuery : IRequest<ApiResponse<List<AnnouncementDto>>>;
