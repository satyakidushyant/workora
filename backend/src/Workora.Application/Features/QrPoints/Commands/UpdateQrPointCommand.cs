using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Commands;

/// <summary>Changes a QR point's name and branch.</summary>
/// <param name="Uuid">The point.</param>
/// <param name="Name">The point name.</param>
/// <param name="BranchId">The branch, or null for every branch.</param>
public sealed record UpdateQrPointCommand(Guid Uuid, string Name, Guid? BranchId) : IRequest<ApiResponse<QrPointDto>>;
