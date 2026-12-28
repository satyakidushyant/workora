using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for aggregation and analytics queries across HRMS modules.
/// </summary>
public interface IAnalyticsRepository
{
    /// <summary>
    /// The active-company figures of the organization dashboard (FR-AC.11): headcount, today's attendance, the latest payroll,
    /// requests waiting for a decision and open vacancies.
    /// </summary>
    Task<CompanyKpiData> GetCompanyKpisAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>
    /// An employee's own dashboard figures (FR-AC.11): their latest payslip of an approved or disbursed run and their own
    /// requests still waiting for a decision.
    /// </summary>
    Task<EmployeeDashboardData> GetEmployeeDashboardAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets executive aggregate dashboard statistics for a company.
    /// </summary>
    Task<(int TotalEmployees, int ActiveEmployees, int OnLeaveToday, int PresentToday, decimal MonthlyPayrollCost)> GetDashboardSummaryAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets departmental headcount distribution.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> GetHeadcountByDepartmentAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets upcoming approved leaves for the next N days.
    /// </summary>
    Task<IReadOnlyList<LeaveRequest>> GetUpcomingLeavesAsync(int companyId, int daysAhead = 7, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets real-time attendance check-in metrics for today.
    /// </summary>
    Task<(int TotalPresent, int OnTime, int Late, int CheckedOut)> GetTodayAttendanceMetricsAsync(int companyId, CancellationToken cancellationToken = default);
}

/// <summary>A company's dashboard figures.</summary>
/// <param name="Headcount">Active employees.</param>
/// <param name="PresentToday">Active employees with an attendance record today that is not absent.</param>
/// <param name="OnLeaveToday">Active employees on approved leave today.</param>
/// <param name="PayrollYear">Year of the latest payroll run that was not cancelled, if any.</param>
/// <param name="PayrollMonth">Its month.</param>
/// <param name="PayrollStatus">Its status.</param>
/// <param name="PendingLeave">Leave requests waiting for a manager or HR.</param>
/// <param name="PendingExpenses">Expense claims waiting for a manager or finance.</param>
/// <param name="PendingLoans">Loan requests waiting for HR or finance.</param>
/// <param name="PendingOvertime">Overtime requests waiting for a manager or HR.</param>
/// <param name="PendingCorrections">Attendance corrections waiting for a decision.</param>
/// <param name="PendingDeclarations">Tax declarations waiting to be verified.</param>
/// <param name="OpenJobs">Published job postings.</param>
/// <param name="Openings">Positions open across them.</param>
public sealed record CompanyKpiData(
    int Headcount,
    int PresentToday,
    int OnLeaveToday,
    int? PayrollYear,
    int? PayrollMonth,
    Enums.PayrollStatus? PayrollStatus,
    int PendingLeave,
    int PendingExpenses,
    int PendingLoans,
    int PendingOvertime,
    int PendingCorrections,
    int PendingDeclarations,
    int OpenJobs,
    int Openings)
{
    /// <summary>Everything waiting for a decision.</summary>
    public int PendingTotal => PendingLeave + PendingExpenses + PendingLoans + PendingOvertime + PendingCorrections + PendingDeclarations;

    /// <summary>Present as a percentage of those expected in (active and not on leave), one decimal; null when nobody is expected.</summary>
    public decimal? AttendanceRate
    {
        get
        {
            var expected = Headcount - OnLeaveToday;
            return expected <= 0 ? null : Math.Round(Math.Min(PresentToday, expected) * 100m / expected, 1, MidpointRounding.AwayFromZero);
        }
    }
}

/// <summary>An employee's latest payslip that they may see.</summary>
public sealed record LatestPayslipData(Guid Uuid, int Year, int Month, decimal GrossSalary, decimal TotalDeductions, decimal NetSalary,
    Enums.PaymentStatus PaymentStatus);

/// <summary>An employee's own dashboard figures; the pending counts are their own requests still waiting for a decision.</summary>
public sealed record EmployeeDashboardData(
    LatestPayslipData? LatestPayslip,
    int PendingLeave,
    int PendingExpenses,
    int PendingLoans,
    int PendingOvertime,
    int PendingCorrections,
    int PendingDeclarations)
{
    /// <summary>All their requests waiting.</summary>
    public int PendingTotal => PendingLeave + PendingExpenses + PendingLoans + PendingOvertime + PendingCorrections + PendingDeclarations;
}
