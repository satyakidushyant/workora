using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Common;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Sends an asset for repair, brings it back, or retires it.</summary>
public record ChangeAssetStatusCommand(int Id, AssetStatusChange Change) : IRequest<ApiResponse<AssetDetailDto>>;
