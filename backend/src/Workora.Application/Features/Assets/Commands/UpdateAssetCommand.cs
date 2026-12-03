using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Changes an asset's details.</summary>
public record UpdateAssetCommand : AssetFields, IRequest<ApiResponse<AssetDetailDto>>
{
    /// <summary>The asset (from the route).</summary>
    public int Id { get; init; }
}
