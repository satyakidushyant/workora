using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Queries;

/// <summary>A gate screen asks, with its display key, for the code to show now.</summary>
/// <param name="Key">The display key from the header.</param>
public sealed record GetQrDisplayCodeQuery(string? Key) : IRequest<ApiResponse<QrDisplayCodeDto>>;
