using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>
/// Handler for <see cref="GetHeadcountReportQuery"/>.
/// </summary>
public class GetHeadcountReportQueryHandler : IRequestHandler<GetHeadcountReportQuery, ApiResponse<HeadcountReportDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetHeadcountReportQueryHandler"/> class.
    /// </summary>
    public GetHeadcountReportQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext)
    {
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HeadcountReportDto>> Handle(GetHeadcountReportQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var effectiveCompanyId = targetCompanyId ?? 1;

        var summary = await _analyticsRepository.GetDashboardSummaryAsync(effectiveCompanyId, cancellationToken);
        var trend = await _analyticsRepository.GetHeadcountTrendAsync(effectiveCompanyId, cancellationToken);

        var trendDtos = trend.Select(t => new HeadcountTrendItemDto(t.MonthYear, t.Headcount, t.Joiners, t.Leavers)).ToList();
        var report = new HeadcountReportDto(summary.TotalEmployees, summary.ActiveEmployees, trendDtos);

        return ApiResponse<HeadcountReportDto>.Success(report);
    }
}
