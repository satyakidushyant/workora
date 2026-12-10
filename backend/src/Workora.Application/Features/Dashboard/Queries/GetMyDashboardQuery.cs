using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>The employee dashboard of the signed-in user.</summary>
public sealed record GetMyDashboardQuery : IRequest<ApiResponse<MyDashboardDto>>;
