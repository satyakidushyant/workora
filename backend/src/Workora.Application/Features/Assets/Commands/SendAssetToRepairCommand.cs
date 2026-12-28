using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Sends an available asset for repair or maintenance and logs why.</summary>
public record SendAssetToRepairCommand(Guid Id, DateOnly SentDate, string Issue, string? Vendor) : IRequest<ApiResponse<AssetDetailDto>>;
