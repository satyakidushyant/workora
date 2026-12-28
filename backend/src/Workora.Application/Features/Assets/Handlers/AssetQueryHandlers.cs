using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Assets.DTOs;
using Workora.Application.Features.Assets.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Handlers;

/// <summary>Handler for the asset queries.</summary>
public class AssetQueryHandlers :
    IRequestHandler<GetAssetsQuery, ApiResponse<AssetPageDto>>,
    IRequestHandler<GetAssetQuery, ApiResponse<AssetDetailDto>>,
    IRequestHandler<GetAssetCategoriesQuery, ApiResponse<IReadOnlyList<string>>>,
    IRequestHandler<GetMyAssetsQuery, ApiResponse<IReadOnlyList<MyAssetDto>>>,
    IRequestHandler<GetAssetRepairsQuery, ApiResponse<AssetRepairLogDto>>
{
    private readonly IAssetRepository _assets;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AssetQueryHandlers(IAssetRepository assets, ISelfServiceEmployeeResolver self, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _assets = assets;
        _self = self;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetPageDto>> Handle(GetAssetsQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var (items, total) = await _assets.GetPagedAsync(companyId, request.Status, request.Category, await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken),
            request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        var counts = await _assets.CountByStatusAsync(companyId, cancellationToken);
        int Count(AssetStatus s) => counts.TryGetValue(s, out var n) ? n : 0;
        return ApiResponse<AssetPageDto>.Success(new AssetPageDto(items.Select(AssetDto.From).ToList(), total, request.PageNumber, request.PageSize,
            new AssetCountsDto(Count(AssetStatus.Available), Count(AssetStatus.Assigned), Count(AssetStatus.InRepair), Count(AssetStatus.Retired))));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(GetAssetQuery request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(await _ids.IdOrNoMatchAsync<Asset>(request.Id, cancellationToken), cancellationToken);
        return asset == null
            ? ApiResponse<AssetDetailDto>.Fail(AssetMessages.NotFound)
            : ApiResponse<AssetDetailDto>.Success(AssetDetailDto.From(asset));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<string>>> Handle(GetAssetCategoriesQuery request, CancellationToken cancellationToken) =>
        ApiResponse<IReadOnlyList<string>>.Success(await _assets.GetCategoriesAsync(await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, cancellationToken));

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<MyAssetDto>>> Handle(GetMyAssetsQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<MyAssetDto>>.Fail(error!);
        }

        var items = await _assets.GetAssignmentsByEmployeeAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<MyAssetDto>>.Success(items.Select(MyAssetDto.From).ToList());
    }

    public async Task<ApiResponse<AssetRepairLogDto>> Handle(GetAssetRepairsQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var repairs = await _assets.GetRepairsAsync(companyId, request.OpenOnly, request.OpenOnly ? null : request.Year,
            AssetRepairLimits.MaxListed, cancellationToken);
        return ApiResponse<AssetRepairLogDto>.Success(new AssetRepairLogDto(repairs.Select(AssetRepairLogItemDto.From).ToList(),
            repairs.Count(r => r.IsOpen), repairs.Sum(r => r.Cost ?? 0m)));
    }
}
