using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Common;

/// <summary>Works out what a report may cover for the signed-in user (FR-36.4: the same checks as every other call).</summary>
public sealed class ReportScopeResolver : IReportScopeResolver
{
    private readonly IReportActorResolver _actors;
    private readonly IReportRepository _reports;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the <see cref="ReportScopeResolver"/> class.</summary>
    public ReportScopeResolver(IReportActorResolver actors, IReportRepository reports, ITenantContext tenant)
    {
        _actors = actors;
        _reports = reports;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public bool CanCombine(ReportActor actor) => actor.CompanyWide && _tenant.AllowedCompanyIds.Count > 1;

    /// <inheritdoc />
    public async Task<ReportAccess> ResolveAsync(bool allCompanies, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanView || companyId is null or <= 0) return new ReportAccess(null, ReportMessages.ActionNotAllowed);

        if (allCompanies)
        {
            if (!CanCombine(actor)) return new ReportAccess(null, ReportMessages.AllCompaniesNotAllowed);
            var companies = await _reports.GetCompaniesAsync(_tenant.AllowedCompanyIds, cancellationToken);
            return new ReportAccess(new ReportScope(actor, companies, null, ReportMessages.AllCompanies, true), null);
        }

        var company = await _reports.GetCompaniesAsync(new[] { companyId.Value }, cancellationToken);
        if (company.Count == 0) return new ReportAccess(null, ReportMessages.ActionNotAllowed);
        if (actor.CompanyWide) return new ReportAccess(new ReportScope(actor, company, null, company[0].Name, false), null);
        if (!actor.EmployeeId.HasValue) return new ReportAccess(null, ReportMessages.NotLinked);
        return new ReportAccess(new ReportScope(actor, company, actor.EmployeeId, ReportMessages.YourTeam, false), null);
    }
}
