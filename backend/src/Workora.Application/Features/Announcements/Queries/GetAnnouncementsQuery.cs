using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Queries;

/// <summary>A page of the active company's announcements, past ones included, the latest start first.</summary>
public sealed record GetAnnouncementsQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<AnnouncementDto>>>;
