using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Registers an asset.</summary>
public record CreateAssetCommand : AssetFields, IRequest<ApiResponse<AssetDetailDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }
}
