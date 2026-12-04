namespace Workora.Application.Features.Reports.Common;

/// <summary>Works out what a report may cover for the signed-in user.</summary>
public interface IReportScopeResolver
{
    /// <summary>
    /// The active company (or, with <paramref name="allCompanies"/>, every company of the caller) for HR and payroll;
    /// the caller's direct reports in the active company for a manager.
    /// </summary>
    Task<ReportAccess> ResolveAsync(bool allCompanies, CancellationToken cancellationToken);

    /// <summary>Whether the caller may combine every company they have.</summary>
    bool CanCombine(ReportActor actor);
}
