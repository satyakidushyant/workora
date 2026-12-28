using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for aggregations, analytics metrics, and dashboard queries.
/// </summary>
public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnalyticsRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public AnalyticsRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<CompanyKpiData> GetCompanyKpisAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default)
    {
        var active = _dbContext.Set<Employee>().Where(e => e.CompanyId == companyId && e.EmploymentStatus == EmploymentStatus.Active);
        var headcount = await active.CountAsync(cancellationToken);
        var present = await _dbContext.Set<AttendanceRecord>()
            .Where(a => a.AttendanceDate == today && a.Status != AttendanceStatus.Absent
                && a.Employee.CompanyId == companyId && a.Employee.EmploymentStatus == EmploymentStatus.Active)
            .Select(a => a.EmployeeId).Distinct().CountAsync(cancellationToken);
        var onLeave = await _dbContext.Set<LeaveRequest>()
            .Where(l => l.Status == LeaveRequestStatus.Approved && l.StartDate <= today && l.EndDate >= today
                && l.Employee.CompanyId == companyId && l.Employee.EmploymentStatus == EmploymentStatus.Active)
            .Select(l => l.EmployeeId).Distinct().CountAsync(cancellationToken);

        // The latest month with regular payroll; run branch by branch (FR-28.1) it shows the status of the run furthest behind.
        var regularRuns = _dbContext.Set<PayrollRun>()
            .Where(p => p.CompanyId == companyId && p.Status != PayrollStatus.Cancelled && p.RunType == PayrollRunType.Regular);
        var payroll = await regularRuns
            .OrderByDescending(p => p.PeriodYear).ThenByDescending(p => p.PeriodMonth)
            .Select(p => new { p.PeriodYear, p.PeriodMonth })
            .FirstOrDefaultAsync(cancellationToken);
        PayrollStatus? payrollStatus = payroll == null
            ? null
            : (PayrollStatus)await regularRuns.Where(p => p.PeriodYear == payroll.PeriodYear && p.PeriodMonth == payroll.PeriodMonth)
                .MinAsync(p => (int)p.Status, cancellationToken);

        var leave = await _dbContext.Set<LeaveRequest>().CountAsync(l => l.Employee.CompanyId == companyId
            && (l.Status == LeaveRequestStatus.PendingManagerApproval || l.Status == LeaveRequestStatus.PendingHrApproval), cancellationToken);
        var expenses = await _dbContext.Set<ExpenseClaim>().CountAsync(x => x.CompanyId == companyId
            && (x.Status == ExpenseStatus.Submitted || x.Status == ExpenseStatus.ManagerApproved), cancellationToken);
        var loans = await _dbContext.Set<LoanRecord>().CountAsync(x => x.CompanyId == companyId
            && (x.Status == LoanStatus.PendingApproval || x.Status == LoanStatus.HrReviewed), cancellationToken);
        var overtime = await _dbContext.Set<OvertimeRequest>().CountAsync(x => x.CompanyId == companyId
            && (x.Status == OvertimeRequestStatus.PendingManagerApproval || x.Status == OvertimeRequestStatus.PendingHrApproval), cancellationToken);
        var corrections = await _dbContext.Set<AttendanceCorrection>().CountAsync(x => x.AttendanceRecord.Employee.CompanyId == companyId
            && (x.Status == CorrectionStatus.Pending || x.Status == CorrectionStatus.ManagerApproved), cancellationToken);
        var declarations = await _dbContext.Set<TaxDeclaration>().CountAsync(x => x.CompanyId == companyId && x.Status == TaxDeclarationStatus.Submitted, cancellationToken);

        var jobs = await _dbContext.Set<JobPosting>()
            .Where(j => j.CompanyId == companyId && j.Status == JobStatus.Published)
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Openings = g.Sum(j => j.Openings) })
            .FirstOrDefaultAsync(cancellationToken);

        return new CompanyKpiData(headcount, present, onLeave, payroll?.PeriodYear, payroll?.PeriodMonth, payrollStatus,
            leave, expenses, loans, overtime, corrections, declarations, jobs?.Count ?? 0, jobs?.Openings ?? 0);
    }

    /// <inheritdoc />
    public async Task<EmployeeDashboardData> GetEmployeeDashboardAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        var payslip = await _dbContext.Set<Payslip>()
            .Where(p => p.EmployeeId == employeeId
                && (p.PayrollRun.Status == PayrollStatus.Approved || p.PayrollRun.Status == PayrollStatus.Disbursed))
            .OrderByDescending(p => p.PayrollRun.PeriodYear).ThenByDescending(p => p.PayrollRun.PeriodMonth).ThenByDescending(p => p.Id)
            .Select(p => new LatestPayslipData(p.Uuid, p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth, p.GrossSalary, p.TotalDeductions,
                p.NetSalary, p.PaymentStatus))
            .FirstOrDefaultAsync(cancellationToken);

        var leave = await _dbContext.Set<LeaveRequest>().CountAsync(l => l.EmployeeId == employeeId
            && (l.Status == LeaveRequestStatus.PendingManagerApproval || l.Status == LeaveRequestStatus.PendingHrApproval), cancellationToken);
        var expenses = await _dbContext.Set<ExpenseClaim>().CountAsync(x => x.EmployeeId == employeeId
            && (x.Status == ExpenseStatus.Submitted || x.Status == ExpenseStatus.ManagerApproved), cancellationToken);
        var loans = await _dbContext.Set<LoanRecord>().CountAsync(x => x.EmployeeId == employeeId
            && (x.Status == LoanStatus.PendingApproval || x.Status == LoanStatus.HrReviewed), cancellationToken);
        var overtime = await _dbContext.Set<OvertimeRequest>().CountAsync(x => x.EmployeeId == employeeId
            && (x.Status == OvertimeRequestStatus.PendingManagerApproval || x.Status == OvertimeRequestStatus.PendingHrApproval), cancellationToken);
        var corrections = await _dbContext.Set<AttendanceCorrection>().CountAsync(x => x.AttendanceRecord.EmployeeId == employeeId
            && (x.Status == CorrectionStatus.Pending || x.Status == CorrectionStatus.ManagerApproved), cancellationToken);
        var declarations = await _dbContext.Set<TaxDeclaration>().CountAsync(x => x.EmployeeId == employeeId && x.Status == TaxDeclarationStatus.Submitted,
            cancellationToken);

        return new EmployeeDashboardData(payslip, leave, expenses, loans, overtime, corrections, declarations);
    }

    /// <inheritdoc />
    public async Task<(int TotalEmployees, int ActiveEmployees, int OnLeaveToday, int PresentToday, decimal MonthlyPayrollCost)> GetDashboardSummaryAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var total = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .CountAsync(e => e.Department != null && e.Department.CompanyId == companyId, cancellationToken);

        var active = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .CountAsync(e => e.Department != null && e.Department.CompanyId == companyId && e.EmploymentStatus == EmploymentStatus.Active, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var onLeave = await _dbContext.Set<LeaveRequest>()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .CountAsync(l => l.Employee.Department != null && l.Employee.Department.CompanyId == companyId && l.Status == LeaveRequestStatus.Approved && l.StartDate <= today && l.EndDate >= today, cancellationToken);

        var present = await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .CountAsync(a => a.Employee.Department != null && a.Employee.Department.CompanyId == companyId && a.AttendanceDate == today && a.Status != AttendanceStatus.Absent, cancellationToken);

        var currentMonth = DateTime.UtcNow.Month;
        var currentYear = DateTime.UtcNow.Year;
        // Every regular run of the month counts: the company-wide one, or each branch run (FR-28.1).
        var payrollCost = await _dbContext.Set<PayrollRun>()
            .Where(p => p.CompanyId == companyId && p.PeriodMonth == currentMonth && p.PeriodYear == currentYear && p.RunType == PayrollRunType.Regular
                && p.Status != PayrollStatus.Draft && p.Status != PayrollStatus.Cancelled)
            .SumAsync(p => p.TotalGrossPay, cancellationToken);

        return (total, active, onLeave, present, payrollCost);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, int>> GetHeadcountByDepartmentAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var counts = await _dbContext.Set<Employee>()
            .Include(e => e.Department)
            .Where(e => e.Department != null && e.Department.CompanyId == companyId && e.EmploymentStatus == EmploymentStatus.Active)
            .GroupBy(e => e.Department!.Name)
            .Select(g => new { Department = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Department, g => g.Count, cancellationToken);

        return counts;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LeaveRequest>> GetUpcomingLeavesAsync(int companyId, int daysAhead = 7, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var targetDate = today.AddDays(daysAhead);

        return await _dbContext.Set<LeaveRequest>()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Include(l => l.LeaveType)
            .Where(l => l.Employee.Department != null && l.Employee.Department.CompanyId == companyId && l.Status == LeaveRequestStatus.Approved && l.StartDate >= today && l.StartDate <= targetDate)
            .OrderBy(l => l.StartDate)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(int TotalPresent, int OnTime, int Late, int CheckedOut)> GetTodayAttendanceMetricsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var records = await _dbContext.Set<AttendanceRecord>()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.Employee.Department != null && a.Employee.Department.CompanyId == companyId && a.AttendanceDate == today)
            .ToListAsync(cancellationToken);

        var present = records.Count(r => r.Status != AttendanceStatus.Absent);
        var onTime = records.Count(r => r.Status == AttendanceStatus.Present);
        var late = records.Count(r => r.Status == AttendanceStatus.Late);
        var checkedOut = records.Count(r => r.CheckOutTime.HasValue);

        return (present, onTime, late, checkedOut);
    }
}
