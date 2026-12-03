using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Queries;

/// <summary>Assets the signed-in employee has or had.</summary>
public record GetMyAssetsQuery : IRequest<ApiResponse<IReadOnlyList<MyAssetDto>>>;
