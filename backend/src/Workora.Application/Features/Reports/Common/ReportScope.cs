using Workora.Application.Features.Reports.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Reports.Common;

/// <summary>
/// What one report covers: the companies, and the manager whose direct reports it is limited to (null for everyone).
/// </summary>
public sealed record ReportScope(ReportActor Actor, IReadOnlyList<ReportCompanyEntry> Companies, int? ManagerId, string Label, bool AllCompanies)
{
    /// <summary>The ids of <see cref="Companies"/>.</summary>
    public IReadOnlyCollection<int> CompanyIds => Companies.Select(c => c.Id).ToList();

    /// <summary>The scope as the reports show it.</summary>
    public ReportScopeDto ToDto() => new(Label, ManagerId.HasValue, AllCompanies);

    /// <summary>A company's name.</summary>
    public string CompanyName(int companyId) => Companies.FirstOrDefault(c => c.Id == companyId)?.Name ?? string.Empty;
}
