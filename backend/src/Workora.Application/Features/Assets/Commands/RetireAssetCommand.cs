using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Retires an asset; an open repair is closed as written off.</summary>
public record RetireAssetCommand(Guid Id) : IRequest<ApiResponse<AssetDetailDto>>;
