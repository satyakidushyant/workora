using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Queries;

/// <summary>
/// Lists platform support access to the current organization, newest first
/// (<c>GET /api/v1/tenant/support-access-log</c>, MT-P-02).
/// </summary>
/// <param name="PageNumber">Page number (1-based).</param>
/// <param name="PageSize">Page size (max 100).</param>
public record GetSupportAccessLogQuery(int PageNumber = 1, int PageSize = 20) : IRequest<ApiResponse<PagedResponse<SupportAccessLogDto>>>;
