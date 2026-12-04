namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Who a report covers: one company, every company of the caller, or the caller's team.</summary>
public sealed record ReportScopeDto(string Label, bool TeamOnly, bool AllCompanies);
