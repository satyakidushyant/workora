using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Queries;

/// <summary>
/// Query to retrieve high-level global SaaS platform metrics.
/// </summary>
public record GetSuperAdminMetricsQuery : IRequest<ApiResponse<SuperAdminMetricsDto>>;
