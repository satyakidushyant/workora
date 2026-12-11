using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Queries;

/// <summary>The active company's QR points, by name (at most <c>QrPointLimits.MaxPointsPerCompany</c>).</summary>
public sealed record GetQrPointsQuery : IRequest<ApiResponse<List<QrPointDto>>>;
