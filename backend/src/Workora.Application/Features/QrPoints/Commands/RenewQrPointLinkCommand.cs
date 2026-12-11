using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Commands;

/// <summary>Issues a new display key for a point; the old link and every code it showed stop working.</summary>
/// <param name="Uuid">The point.</param>
public sealed record RenewQrPointLinkCommand(Guid Uuid) : IRequest<ApiResponse<IssuedQrPointKeyDto>>;
