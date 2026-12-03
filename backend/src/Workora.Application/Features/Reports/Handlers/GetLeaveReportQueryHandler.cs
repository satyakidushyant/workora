using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>
/// Handler for <see cref="GetLeaveReportQuery"/>.
/// </summary>
public class GetLeaveReportQueryHandler : IRequestHandler<GetLeaveReportQuery, ApiResponse<LeaveReportDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveReportQueryHandler"/> class.
    /// </summary>
    public GetLeaveReportQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext)
    {
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveReportDto>> Handle(GetLeaveReportQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var effectiveCompanyId = targetCompanyId ?? 1;

        var year = request.Year ?? DateTime.UtcNow.Year;
        var utilization = await _analyticsRepository.GetLeaveUtilizationAsync(effectiveCompanyId, year, cancellationToken);

        var report = new LeaveReportDto(year, utilization);
        return ApiResponse<LeaveReportDto>.Success(report);
    }
}
