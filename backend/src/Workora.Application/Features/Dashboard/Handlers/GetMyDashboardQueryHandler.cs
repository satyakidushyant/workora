using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>Handler for <see cref="GetMyDashboardQuery"/> (FR-AC.11): only the caller's own figures.</summary>
public class GetMyDashboardQueryHandler : IRequestHandler<GetMyDashboardQuery, ApiResponse<MyDashboardDto>>
{
    private readonly IAnalyticsRepository _analytics;
    private readonly ISelfServiceEmployeeResolver _self;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetMyDashboardQueryHandler(IAnalyticsRepository analytics, ISelfServiceEmployeeResolver self)
    {
        _analytics = analytics;
        _self = self;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyDashboardDto>> Handle(GetMyDashboardQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<MyDashboardDto>.Fail(error!);
        }

        var d = await _analytics.GetEmployeeDashboardAsync(employee.Id, cancellationToken);
        var payslip = d.LatestPayslip is { } p
            ? new MyLatestPayslipDto(p.Uuid, p.Year, p.Month, p.GrossSalary, p.TotalDeductions, p.NetSalary, p.PaymentStatus)
            : null;
        return ApiResponse<MyDashboardDto>.Success(new MyDashboardDto(payslip, new PendingApprovalsDto(d.PendingLeave, d.PendingExpenses, d.PendingLoans,
            d.PendingOvertime, d.PendingCorrections, d.PendingDeclarations, d.PendingTotal)));
    }
}
