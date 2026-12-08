using MediatR;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.OrgChart.Queries;

/// <summary>Gets the organization chart (FR-08.3); <c>AllCompanies</c> (TenantAdmin only) combines every company of the organization.</summary>
/// <param name="AllCompanies">Every company instead of the active one.</param>
public sealed record GetOrgChartQuery(bool AllCompanies = false) : IRequest<ApiResponse<OrgChartDto>>;
