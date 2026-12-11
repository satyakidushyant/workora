using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>
/// Query to retrieve executive top-level summary metrics.
/// </summary>
public record GetDashboardSummaryQuery(Guid? CompanyId = null) : IRequest<ApiResponse<DashboardSummaryDto>>;
