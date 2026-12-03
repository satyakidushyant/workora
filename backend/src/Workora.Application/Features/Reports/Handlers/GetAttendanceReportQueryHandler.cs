using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>
/// Handler for <see cref="GetAttendanceReportQuery"/>.
/// </summary>
public class GetAttendanceReportQueryHandler : IRequestHandler<GetAttendanceReportQuery, ApiResponse<AttendanceReportDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAttendanceReportQueryHandler"/> class.
    /// </summary>
    public GetAttendanceReportQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext)
    {
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceReportDto>> Handle(GetAttendanceReportQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var effectiveCompanyId = targetCompanyId ?? 1;

        var metrics = await _analyticsRepository.GetTodayAttendanceMetricsAsync(effectiveCompanyId, cancellationToken);
        var report = new AttendanceReportDto(metrics.TotalPresent, metrics.OnTime, metrics.Late, metrics.CheckedOut);
        return ApiResponse<AttendanceReportDto>.Success(report);
    }
}
