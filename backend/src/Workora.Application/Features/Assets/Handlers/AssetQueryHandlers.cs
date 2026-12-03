using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Assets.DTOs;
using Workora.Application.Features.Assets.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Handlers;

/// <summary>Handler for the asset queries.</summary>
public class AssetQueryHandlers :
    IRequestHandler<GetAssetsQuery, ApiResponse<AssetPageDto>>,
    IRequestHandler<GetAssetQuery, ApiResponse<AssetDetailDto>>,
    IRequestHandler<GetAssetCategoriesQuery, ApiResponse<IReadOnlyList<string>>>,
    IRequestHandler<GetMyAssetsQuery, ApiResponse<IReadOnlyList<MyAssetDto>>>
{
    private readonly IAssetRepository _assets;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AssetQueryHandlers(IAssetRepository assets, ISelfServiceEmployeeResolver self, ITenantContext tenant)
    {
        _assets = assets;
        _self = self;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetPageDto>> Handle(GetAssetsQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId(request.CompanyId) ?? -1;
        var (items, total) = await _assets.GetPagedAsync(companyId, request.Status, request.Category, request.EmployeeId,
            request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        var counts = await _assets.CountByStatusAsync(companyId, cancellationToken);
        int Count(AssetStatus s) => counts.TryGetValue(s, out var n) ? n : 0;
        return ApiResponse<AssetPageDto>.Success(new AssetPageDto(items.Select(AssetDto.From).ToList(), total, request.PageNumber, request.PageSize,
            new AssetCountsDto(Count(AssetStatus.Available), Count(AssetStatus.Assigned), Count(AssetStatus.InRepair), Count(AssetStatus.Retired))));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AssetDetailDto>> Handle(GetAssetQuery request, CancellationToken cancellationToken)
    {
        var asset = await _assets.GetWithAssignmentsAsync(request.Id, cancellationToken);
        return asset == null
            ? ApiResponse<AssetDetailDto>.Fail(ResponseMessage.AssetNotFound.GetDescription())
            : ApiResponse<AssetDetailDto>.Success(AssetDetailDto.From(asset));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<string>>> Handle(GetAssetCategoriesQuery request, CancellationToken cancellationToken) =>
        ApiResponse<IReadOnlyList<string>>.Success(await _assets.GetCategoriesAsync(_tenant.ResolveCompanyId(request.CompanyId) ?? -1, cancellationToken));

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<MyAssetDto>>> Handle(GetMyAssetsQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<MyAssetDto>>.Fail(error!.Value.GetDescription());
        }

        var items = await _assets.GetAssignmentsByEmployeeAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<MyAssetDto>>.Success(items.Select(MyAssetDto.From).ToList());
    }
}
