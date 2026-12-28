using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Brings an asset back from repair into stock, logging the cost and outcome.</summary>
public record CompleteAssetRepairCommand(Guid Id, DateOnly ReturnedDate, string? Vendor, decimal? Cost, string? Notes) : IRequest<ApiResponse<AssetDetailDto>>;
