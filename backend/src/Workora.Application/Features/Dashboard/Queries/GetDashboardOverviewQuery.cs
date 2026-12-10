using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>The organization dashboard for the active company; the owner also gets the organization summary.</summary>
public sealed record GetDashboardOverviewQuery : IRequest<ApiResponse<DashboardOverviewDto>>;
