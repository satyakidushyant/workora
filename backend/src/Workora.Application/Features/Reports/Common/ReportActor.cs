namespace Workora.Application.Features.Reports.Common;

/// <summary>
/// The signed-in user, as Reports sees them.
/// </summary>
/// <param name="EmployeeId">Their employee profile, if linked.</param>
/// <param name="CanView">Holds <c>reports.view</c>.</param>
/// <param name="CanExport">Holds <c>reports.export</c>.</param>
/// <param name="CompanyWide">Sees the whole company (HR with <c>employees.update</c>, or payroll with <c>payroll.view</c>);
/// otherwise only their direct reports.</param>
/// <param name="CanSeePayroll">Holds <c>payroll.view</c>, so payroll cost is shown.</param>
public sealed record ReportActor(int? EmployeeId, bool CanView, bool CanExport, bool CompanyWide, bool CanSeePayroll)
{
    /// <summary>Whether the reports cover only the actor's team.</summary>
    public bool TeamOnly => !CompanyWide;
}
