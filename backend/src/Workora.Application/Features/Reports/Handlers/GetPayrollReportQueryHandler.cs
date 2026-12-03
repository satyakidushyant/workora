using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Reports.DTOs;
using Workora.Application.Features.Reports.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>
/// Handler for <see cref="GetPayrollReportQuery"/>.
/// </summary>
public class GetPayrollReportQueryHandler : IRequestHandler<GetPayrollReportQuery, ApiResponse<PayrollReportDto>>
{
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayrollReportQueryHandler"/> class.
    /// </summary>
    public GetPayrollReportQueryHandler(
        IAnalyticsRepository analyticsRepository,
        ITenantContext tenantContext)
    {
        _analyticsRepository = analyticsRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollReportDto>> Handle(GetPayrollReportQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var effectiveCompanyId = targetCompanyId ?? 1;

        var history = await _analyticsRepository.GetPayrollExpenseTrendAsync(effectiveCompanyId, cancellationToken);
        var historyDtos = history.Select(h => new PayrollExpenseItemDto(h.Period, h.GrossTotal, h.DeductionsTotal, h.NetTotal)).ToList();

        var report = new PayrollReportDto(historyDtos);
        return ApiResponse<PayrollReportDto>.Success(report);
    }
}
