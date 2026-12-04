namespace Workora.Application.Features.Reports.DTOs;

/// <summary>What the caller may see in Reports.</summary>
/// <param name="TeamOnly">The reports cover only the caller's direct reports.</param>
/// <param name="CanSeePayroll">Payroll cost is shown.</param>
/// <param name="CanExport">Reports can be downloaded as Excel files.</param>
/// <param name="CanSeeAllCompanies">The caller may combine every company they have.</param>
/// <param name="ScopeLabel">The company's name, or "Your team".</param>
public sealed record ReportOptionsDto(bool TeamOnly, bool CanSeePayroll, bool CanExport, bool CanSeeAllCompanies, string ScopeLabel);
