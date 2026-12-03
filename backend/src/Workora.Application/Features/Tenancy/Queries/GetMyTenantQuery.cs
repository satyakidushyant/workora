using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Queries;

/// <summary>
/// Gets the current organization's profile, plan, usage and modules (<c>GET /api/v1/tenant</c>).
/// </summary>
public record GetMyTenantQuery : IRequest<ApiResponse<TenantProfileDto>>;
