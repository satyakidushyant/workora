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
/// Handler for <see cref="GetTodayAttendanceDashboardQuery"/>.
/// </summary>
public class GetTodayAttendanceDashboardQueryHandler : IRequestHandler<GetTodayAttendanceDashboardQuery, ApiResponse<TodayAttendanceDashboardDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetTodayAttendanceDashboardQueryHandler"/> class.
    /// </summary>
    public GetTodayAttendanceDashboardQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TodayAttendanceDashboardDto>> Handle(GetTodayAttendanceDashboardQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        var effectiveCompanyId = targetCompanyId ?? 0;

        if (effectiveCompanyId <= 0 && targetCompanyId.HasValue)
        {
            return ApiResponse<TodayAttendanceDashboardDto>.Success(new TodayAttendanceDashboardDto(0, 0, 0, 0));
        }

        var metrics = await _analyticsRepository.GetTodayAttendanceMetricsAsync(effectiveCompanyId, cancellationToken);
        var dto = new TodayAttendanceDashboardDto(
            metrics.TotalPresent,
            metrics.OnTime,
            metrics.Late,
            metrics.CheckedOut);

        return ApiResponse<TodayAttendanceDashboardDto>.Success(dto);
    }
}
