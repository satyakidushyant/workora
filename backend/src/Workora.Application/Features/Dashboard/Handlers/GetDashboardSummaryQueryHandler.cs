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
/// Handler for <see cref="GetDashboardSummaryQuery"/> that computes executive HRMS dashboard summary statistics.
/// </summary>
public class GetDashboardSummaryQueryHandler : IRequestHandler<GetDashboardSummaryQuery, ApiResponse<DashboardSummaryDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDashboardSummaryQueryHandler"/> class.
    /// </summary>
    /// <param name="analyticsRepository">The analytics repository.</param>
    /// <param name="tenantContext">The tenant context.</param>
    public GetDashboardSummaryQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardSummaryDto>> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        var effectiveCompanyId = targetCompanyId ?? 0;

        if (effectiveCompanyId <= 0 && targetCompanyId.HasValue)
        {
            return ApiResponse<DashboardSummaryDto>.Success(new DashboardSummaryDto(0, 0, 0, 0, 0));
        }

        var summary = await _analyticsRepository.GetDashboardSummaryAsync(effectiveCompanyId, cancellationToken);
        var dto = new DashboardSummaryDto(
            summary.TotalEmployees,
            summary.ActiveEmployees,
            summary.OnLeaveToday,
            summary.PresentToday,
            summary.MonthlyPayrollCost);

        return ApiResponse<DashboardSummaryDto>.Success(dto);
    }
}
