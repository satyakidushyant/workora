using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>
/// Handler for <see cref="GetHeadcountByDepartmentQuery"/>.
/// </summary>
public class GetHeadcountByDepartmentQueryHandler : IRequestHandler<GetHeadcountByDepartmentQuery, ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetHeadcountByDepartmentQueryHandler"/> class.
    /// </summary>
    public GetHeadcountByDepartmentQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>> Handle(GetHeadcountByDepartmentQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        var effectiveCompanyId = targetCompanyId ?? 0;

        if (effectiveCompanyId <= 0 && targetCompanyId.HasValue)
        {
            return ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>.Success(Array.Empty<DepartmentHeadcountDto>());
        }

        var dict = await _analyticsRepository.GetHeadcountByDepartmentAsync(effectiveCompanyId, cancellationToken);
        var list = dict.Select(kv => new DepartmentHeadcountDto(kv.Key, kv.Value)).ToList();
        return ApiResponse<IReadOnlyList<DepartmentHeadcountDto>>.Success(list);
    }
}
