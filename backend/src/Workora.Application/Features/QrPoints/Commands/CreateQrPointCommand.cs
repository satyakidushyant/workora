using MediatR;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Commands;

/// <summary>Adds a QR point to the active company and issues its display key.</summary>
/// <param name="Name">The point name.</param>
/// <param name="BranchId">The branch, or null for every branch.</param>
public sealed record CreateQrPointCommand(string Name, Guid? BranchId) : IRequest<ApiResponse<IssuedQrPointKeyDto>>;
