using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Hands an available asset to an employee.</summary>
public record AssignAssetCommand(int Id, int EmployeeId, DateOnly AssignedDate, string? Notes) : IRequest<ApiResponse<AssetDetailDto>>;
