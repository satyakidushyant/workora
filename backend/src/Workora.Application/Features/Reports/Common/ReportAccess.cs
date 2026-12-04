namespace Workora.Application.Features.Reports.Common;

/// <summary>The scope of a report, or why it cannot be shown.</summary>
public sealed record ReportAccess(ReportScope? Scope, string? Error);
