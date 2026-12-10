using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>Handler for <see cref="GetDashboardOverviewQuery"/> (FR-AC.11).</summary>
public class GetDashboardOverviewQueryHandler : IRequestHandler<GetDashboardOverviewQuery, ApiResponse<DashboardOverviewDto>>
{
    private readonly IAnalyticsRepository _analytics;
    private readonly ICompanyRepository _companies;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantSubscriptionReader _subscription;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetDashboardOverviewQueryHandler(IAnalyticsRepository analytics, ICompanyRepository companies, ITenantContext tenantContext,
        ICurrentUserService currentUser, ITenantSubscriptionReader subscription, IDateTimeProvider clock)
    {
        _analytics = analytics;
        _companies = companies;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _subscription = subscription;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<DashboardOverviewDto>> Handle(GetDashboardOverviewQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var companyId = _tenantContext.ResolveCompanyId() ?? -1;
        var company = await _companies.GetByIdAsync(companyId, cancellationToken);
        var kpis = await _analytics.GetCompanyKpisAsync(companyId, today, cancellationToken);
        var current = ToDto(company?.Name ?? string.Empty, kpis);

        OrganizationSummaryDto? organization = null;
        if (_tenantContext.TenantId is { } tenantId && !_tenantContext.IsPlatformUser && TenantAdminGuard.CallerIsOwner(_currentUser, _tenantContext))
        {
            var rows = new List<CompanyRowDto>();
            foreach (var c in (await _companies.GetAllCompaniesAsync(cancellationToken)).OrderByDescending(c => c.IsActive).ThenBy(c => c.Name))
            {
                var k = c.Id == companyId ? kpis : await _analytics.GetCompanyKpisAsync(c.Id, today, cancellationToken);
                rows.Add(new CompanyRowDto(c.Uuid, c.Name, c.IsActive, c.Id == companyId, k.Headcount, k.PresentToday, k.AttendanceRate, k.PendingTotal,
                    Payroll(k)));
            }

            var plan = await _subscription.ReadAsync(tenantId, cancellationToken);
            organization = new OrganizationSummaryDto(plan.SeatsUsed, plan.SeatLimit, plan.CompaniesUsed, plan.CompanyLimit,
                rows.Sum(r => r.Headcount), rows.Sum(r => r.PresentToday), rows.Sum(r => r.PendingApprovals), rows);
        }

        return ApiResponse<DashboardOverviewDto>.Success(new DashboardOverviewDto(current, organization));
    }

    private static PayrollStandingDto? Payroll(CompanyKpiData k) =>
        k is { PayrollYear: { } y, PayrollMonth: { } m, PayrollStatus: { } s } ? new PayrollStandingDto(y, m, s) : null;

    /// <summary>The company's figures as shown on the dashboard.</summary>
    public static CompanyKpisDto ToDto(string name, CompanyKpiData k) => new(name, k.Headcount, k.PresentToday, k.OnLeaveToday, k.AttendanceRate,
        Payroll(k), new PendingApprovalsDto(k.PendingLeave, k.PendingExpenses, k.PendingLoans, k.PendingOvertime, k.PendingCorrections,
            k.PendingDeclarations, k.PendingTotal), k.OpenJobs, k.Openings);
}
