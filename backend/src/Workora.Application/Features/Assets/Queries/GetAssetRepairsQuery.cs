using MediatR;
using Workora.Application.Features.Assets.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Queries;

/// <summary>The company's repair log: open repairs only, or the repairs sent in a year (all when no year).</summary>
public record GetAssetRepairsQuery(Guid? CompanyId, bool OpenOnly, int? Year) : IRequest<ApiResponse<AssetRepairLogDto>>;
