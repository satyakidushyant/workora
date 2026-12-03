using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Takes an asset back from its holder.</summary>
public record ReturnAssetCommand(int Id, DateOnly ReturnedDate, string? Condition, bool NeedsRepair) : IRequest<ApiResponse<AssetDetailDto>>;
