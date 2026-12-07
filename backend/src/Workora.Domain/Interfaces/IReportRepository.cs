namespace Workora.Domain.Interfaces;

/// <summary>
/// Reads the data behind the standard reports (FR-36.2). Every read is limited to <c>companyIds</c> and, when
/// <c>managerId</c> is given, to that manager's direct reports.
/// </summary>
public interface IReportRepository
{
    /// <summary>The companies, with their names.</summary>
    Task<IReadOnlyList<ReportCompanyEntry>> GetCompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>Every employee, current or gone.</summary>
    Task<IReadOnlyList<ReportPersonEntry>> GetPeopleAsync(IReadOnlyCollection<int> companyIds, int? managerId, CancellationToken cancellationToken = default);

    /// <summary>Leave requests starting in <paramref name="year"/>.</summary>
    Task<IReadOnlyList<ReportLeaveEntry>> GetLeaveAsync(IReadOnlyCollection<int> companyIds, int? managerId, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Days allocated in <paramref name="year"/> to people in place, by company and leave type: a stored balance where there is one,
    /// otherwise the active type's annual quota.
    /// </summary>
    Task<IReadOnlyList<ReportLeaveAllocationEntry>> GetLeaveAllocationsAsync(IReadOnlyCollection<int> companyIds, int? managerId, int year,
        CancellationToken cancellationToken = default);

    /// <summary>Attendance days from <paramref name="from"/> to <paramref name="to"/>, by company, department and status.</summary>
    Task<IReadOnlyList<ReportAttendanceEntry>> GetAttendanceAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Payslip totals of approved or disbursed payroll from (<paramref name="fromYear"/>, <paramref name="fromMonth"/>) on.</summary>
    Task<IReadOnlyList<ReportPayrollEntry>> GetPayrollAsync(IReadOnlyCollection<int> companyIds, int fromYear, int fromMonth,
        CancellationToken cancellationToken = default);

    /// <summary>Employees in scope for the report builder, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<ReportEmployeeRow>> GetEmployeeRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Leave requests starting between <paramref name="from"/> and <paramref name="to"/>, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<ReportLeaveRow>> GetLeaveRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Attendance days between <paramref name="from"/> and <paramref name="to"/>, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<ReportAttendanceRow>> GetAttendanceRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Overtime requests for days between <paramref name="from"/> and <paramref name="to"/>, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<ReportOvertimeRow>> GetOvertimeRowsAsync(IReadOnlyCollection<int> companyIds, int? managerId, DateOnly from, DateOnly to, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Payslips of approved or disbursed runs for months <paramref name="fromPeriod"/> to <paramref name="toPeriod"/> (year × 12 + month).</summary>
    Task<IReadOnlyList<ReportPayslipRow>> GetPayslipRowsAsync(IReadOnlyCollection<int> companyIds, int fromPeriod, int toPeriod, int limit,
        CancellationToken cancellationToken = default);
}
