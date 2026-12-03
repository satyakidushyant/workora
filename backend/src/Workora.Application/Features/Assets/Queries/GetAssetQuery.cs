using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Queries;

/// <summary>An asset with its hand-over history.</summary>
public record GetAssetQuery(int Id) : IRequest<ApiResponse<AssetDetailDto>>;
