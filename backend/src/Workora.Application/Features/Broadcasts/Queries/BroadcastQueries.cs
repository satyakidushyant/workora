using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Broadcasts.Queries;

/// <summary>Sent broadcasts, newest first.</summary>
public sealed record GetBroadcastsQuery(int PageNumber = 1, int PageSize = 20) : IRequest<ApiResponse<PagedResult<BroadcastDto>>>;

/// <summary>Whom a broadcast to all or to the chosen organizations would reach.</summary>
public sealed record GetBroadcastAudienceQuery(bool AllOrganizations, IReadOnlyList<Guid>? OrganizationUuids)
    : IRequest<ApiResponse<BroadcastAudienceDto>>;

