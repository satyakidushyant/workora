using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Hands an available asset to an employee.</summary>
public record AssignAssetCommand(Guid Id, Guid EmployeeId, DateOnly AssignedDate, string? Notes) : IRequest<ApiResponse<AssetDetailDto>>;
