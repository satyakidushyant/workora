using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Commands;

/// <summary>Turns a QR point on or off.</summary>
/// <param name="Uuid">The point.</param>
/// <param name="Active">Whether it is on.</param>
public sealed record SetQrPointActiveCommand(Guid Uuid, bool Active) : IRequest<ApiResponse<QrPointDto>>;
